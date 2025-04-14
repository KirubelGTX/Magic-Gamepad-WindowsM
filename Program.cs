using Magic_Gamepad;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MagicGamepad
{

    internal static class Program
    {
        private static readonly string mutexName = "SingleInstanceAppMutex";
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            using (Mutex mutex = new Mutex(false, mutexName, out bool createdNew))
            {
                // Check if the mutex is already acquired
                if (!createdNew)
                {
                    // Another instance is running, show a message and exit
                    MessageBox.Show("The application is already running.", "MagicGamepad", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Run the application
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Form1());
            }
        }
    }
}
