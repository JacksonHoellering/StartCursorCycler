using System;
using System.Windows.Forms;

namespace StartCursorCycler
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Run the hidden background form
            Application.Run(new HiddenForm());
        }
    }
}
