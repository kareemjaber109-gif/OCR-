using System;
using System.Windows.Forms;
using System.IO;

namespace CardScannerApp
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Console.WriteLine("بدأ تشغيل البرنامج...");
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => {
                LogException(e.ExceptionObject as Exception);
            };
            Application.ThreadException += (s, e) => {
                LogException(e.Exception);
            };

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            
            try 
            {
                Application.Run(new Form1());
            }
            catch (Exception ex)
            {
                LogException(ex);
            }
        }

        static void LogException(Exception ex)
        {
            string msg = $"حدث خطأ غير متوقع:\n\n{ex?.Message}\n\n{ex?.StackTrace}";
            if (ex?.InnerException != null)
            {
                msg += $"\n\nInner Exception: {ex.InnerException.Message}";
            }
            MessageBox.Show(msg, "خطأ في البرنامج", MessageBoxButtons.OK, MessageBoxIcon.Error);
            
            // Also log to file for safety
            try {
                File.WriteAllText("crash_log.txt", msg);
            } catch { }
        }
    }
}
