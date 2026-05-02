using System;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using MarkdownEditor.Resources;

namespace MarkdownEditor
{
    internal static class Program
    {
        private const string MutexName = "MarkdownEditor_SingleInstance_Mutex";
        private const string PipeName = "MarkdownEditor_IPC_Pipe";
        private static Mutex? _mutex;
        private static MainForm? _mainForm;
        
        // Windows API for forcing window to foreground
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);
        
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr processId);
        
        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
        
        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();
        
        private const int SW_RESTORE = 9;
        
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            // Check for icon generation command
            if (args.Length > 0 && args[0] == "--generate-icon")
            {
                string iconPath = args.Length > 1 ? args[1] : "app.ico";
                IconGenerator.SaveIconToFile(iconPath);
                Console.WriteLine($"Icon saved to: {iconPath}");
                return;
            }

            // Get file path from command line
            string? filePath = args.Length > 0 ? args[0] : null;
            
            // Try to create mutex for single instance
            bool createdNew;
            _mutex = new Mutex(true, MutexName, out createdNew);
            
            if (!createdNew)
            {
                // Another instance is already running
                // Send file path to existing instance via named pipe
                if (!string.IsNullOrEmpty(filePath))
                {
                    SendFilePathToExistingInstance(filePath);
                }
                else
                {
                    // Just activate the existing window
                    SendFilePathToExistingInstance("__ACTIVATE__");
                }
                return;
            }
            
            try
            {
                // Set up global exception handlers
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += Application_ThreadException;
                AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

                ApplicationConfiguration.Initialize();
                Application.SetHighDpiMode(HighDpiMode.SystemAware);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                
                // Start named pipe server for IPC
                StartPipeServer();
                
                // Pass command-line argument (file path) to MainForm if provided
                _mainForm = new MainForm(filePath);
                Application.Run(_mainForm);
            }
            finally
            {
                _mutex?.ReleaseMutex();
                _mutex?.Dispose();
            }
        }
        
        private static void StartPipeServer()
        {
            var thread = new Thread(PipeServerThread)
            {
                IsBackground = true
            };
            thread.Start();
        }
        
        private static void PipeServerThread()
        {
            while (true)
            {
                try
                {
                    using var server = new NamedPipeServerStream(PipeName, PipeDirection.In);
                    server.WaitForConnection();
                    
                    using var reader = new StreamReader(server);
                    string? message = reader.ReadLine();
                    
                    if (!string.IsNullOrEmpty(message) && _mainForm != null)
                    {
                        if (message == "__ACTIVATE__")
                        {
                            // Just activate the window
                            _mainForm.Invoke(new Action(() =>
                            {
                                ForceForegroundWindow(_mainForm);
                            }));
                        }
                        else
                        {
                            // Open the file
                            _mainForm.OpenFileFromExternal(message);
                        }
                    }
                }
                catch
                {
                    // Ignore pipe errors, continue listening
                }
            }
        }
        
        private static void SendFilePathToExistingInstance(string filePath)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
                client.Connect(1000); // 1 second timeout
                
                using var writer = new StreamWriter(client);
                writer.WriteLine(filePath);
                writer.Flush();
            }
            catch
            {
                // Failed to connect to existing instance
            }
        }
        
        /// <summary>
        /// Forces a window to the foreground using Windows API
        /// </summary>
        public static void ForceForegroundWindow(Form form)
        {
            IntPtr hWnd = form.Handle;
            
            // Show the form if hidden
            form.Show();
            
            // Restore if minimized
            if (IsIconic(hWnd))
            {
                ShowWindow(hWnd, SW_RESTORE);
            }
            
            // Get the foreground window's thread
            IntPtr foregroundWindow = GetForegroundWindow();
            uint foregroundThread = GetWindowThreadProcessId(foregroundWindow, IntPtr.Zero);
            uint currentThread = GetCurrentThreadId();
            
            // Attach input threads to allow SetForegroundWindow to work
            if (foregroundThread != currentThread)
            {
                AttachThreadInput(foregroundThread, currentThread, true);
                SetForegroundWindow(hWnd);
                AttachThreadInput(foregroundThread, currentThread, false);
            }
            else
            {
                SetForegroundWindow(hWnd);
            }
            
            // Also use WinForms methods as backup
            form.Activate();
            form.BringToFront();
        }

        private static void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
        {
            MessageBox.Show(
                $"An error occurred: {e.Exception.Message}\n\nStack Trace:\n{e.Exception.StackTrace}",
                "Application Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var exception = e.ExceptionObject as Exception;
            MessageBox.Show(
                $"A fatal error occurred: {exception?.Message}\n\nStack Trace:\n{exception?.StackTrace}",
                "Fatal Application Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
