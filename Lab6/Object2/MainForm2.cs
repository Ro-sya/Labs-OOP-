using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Object2
{
    public partial class MainForm2 : Form
    {
        private const int WM_COPYDATA = 0x004A;
        private const int WM_USER = 0x0400;
        private const int MSG_DATA_READY = WM_USER + 1;

        [StructLayout(LayoutKind.Sequential)]
        private struct COPYDATASTRUCT
        {
            public IntPtr dwData;
            public int cbData;
            public IntPtr lpData;
        }

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        private ListBox listPoints;
        private Random rnd = new Random();

        public MainForm2()
        {
            Text = "Object2 — Точки (x, y)";
            Size = new Size(350, 400);

            listPoints = new ListBox { Dock = DockStyle.Fill };
            Controls.Add(listPoints);
        }

        private void MainForm2_Load(object sender, EventArgs e)
        {
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_COPYDATA)
            {
                COPYDATASTRUCT cds = (COPYDATASTRUCT)Marshal.PtrToStructure(m.LParam, typeof(COPYDATASTRUCT));
                string msg = Marshal.PtrToStringUni(cds.lpData) ?? "";
                msg = msg.TrimEnd('\0');

                ProcessParameters(msg, m.WParam);
                m.Result = (IntPtr)1;
                return;
            }

            base.WndProc(ref m);
        }

        private void ProcessParameters(string data, IntPtr managerHwnd)
        {
            string[] parts = data.Split(';');
            if (parts.Length < 5) return;

            int nPoint = int.Parse(parts[0]);
            int xMin = int.Parse(parts[1]);
            int xMax = int.Parse(parts[2]);
            int yMin = int.Parse(parts[3]);
            int yMax = int.Parse(parts[4]);

            listPoints.Items.Clear();
            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < nPoint; i++)
            {
                int x = rnd.Next(xMin, xMax + 1);
                int y = rnd.Next(yMin, yMax + 1);

                listPoints.Items.Add($"{i + 1}: ({x}; {y})");
                sb.AppendLine($"{x}\t{y}");
            }

            try
            {
                Clipboard.SetText(sb.ToString());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка буфера обміну: " + ex.Message);
            }

            PostMessage(managerHwnd, MSG_DATA_READY, Handle, IntPtr.Zero);
        }
    }
}