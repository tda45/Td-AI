using System;
using System.Windows.Forms;

namespace TdAI_Proje
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Form1'i başlatan asıl komut budur:
            Application.Run(new Form1()); 
        }
    }
}