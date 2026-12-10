using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Lab6
{
    public partial class Form1 : Form
    {
        private const int WM_COPYDATA = 0x004A;
        private const int WM_CLOSE = 0x0010;
        private const int WM_USER = 0x0400;
        private const int MSG_DATA_READY = WM_USER + 1; // Object2 -> Lab6
        private const int MSG_DRAW = WM_USER + 2;       // Lab6 -> Object3
        private const int MSG_DRAW_DONE = WM_USER + 3;  // Object3 -> Lab6

        [StructLayout(LayoutKind.Sequential)]
        private struct COPYDATASTRUCT
        {
            public IntPtr dwData;
            public int cbData;
            public IntPtr lpData;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, ref COPYDATASTRUCT lParam);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

        private enum State
        {
            Idle,
            WaitingObject2,
            WaitingObject3
        }

        private State state = State.Idle;
        private Process proc2;
        private Process proc3;
        private IntPtr hwnd2 = IntPtr.Zero;
        private IntPtr hwnd3 = IntPtr.Zero;
        private string currentParams = "";
        private TextBox txtLog;

        public Form1()
        {
            Text = "Lab6 (Варіант 0)";
            Size = new Size(650, 240);
            StartPosition = FormStartPosition.Manual;
            Location = new Point(50, 20);

            MenuStrip menu = new MenuStrip();
            ToolStripMenuItem workMenu = new ToolStripMenuItem("Робота");
            ToolStripMenuItem runItem = new ToolStripMenuItem("Запустити...");
            ToolStripMenuItem exitItem = new ToolStripMenuItem("Вихід");

            runItem.Click += RunItem_Click;
            exitItem.Click += (s, e) => Close();

            workMenu.DropDownItems.Add(runItem);
            workMenu.DropDownItems.Add(new ToolStripSeparator());
            workMenu.DropDownItems.Add(exitItem);
            menu.Items.Add(workMenu);

            txtLog = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Fill
            };

            Controls.Add(txtLog);
            Controls.Add(menu);
            MainMenuStrip = menu;
        }

        private void Log(string msg)
        {
            txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + " — " + msg + Environment.NewLine);
        }

        private void RunItem_Click(object sender, EventArgs e)
        {
            if (state != State.Idle)
            {
                MessageBox.Show("Завдання вже виконується.");
                return;
            }

            using (ParamsDialog dlg = new ParamsDialog())
            {
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                currentParams = $"{dlg.NPoint};{dlg.XMin};{dlg.XMax};{dlg.YMin};{dlg.YMax}";
            }

            try
            {
                hwnd2 = EnsureProcessRunning("Object2", ref proc2);
                hwnd3 = EnsureProcessRunning("Object3", ref proc3);

                ArrangeWindows();

                state = State.WaitingObject2;
                Log("Lab6 -> Object2: параметри " + currentParams);
                SendText(hwnd2, Handle, currentParams);
            }
            catch (Exception ex)
            {
                Log("Помилка: " + ex.Message);
                state = State.Idle;
            }
        }

        private IntPtr EnsureProcessRunning(string exeNameWithoutExt, ref Process proc)
        {
            if (proc != null && !proc.HasExited)
            {
                proc.Refresh();
                if (proc.MainWindowHandle != IntPtr.Zero)
                {
                    Log($"{exeNameWithoutExt} уже запущений.");
                    return proc.MainWindowHandle;
                }
            }

            Process[] existing = Process.GetProcessesByName(exeNameWithoutExt);
            if (existing.Length > 0)
            {
                proc = existing[0];
                proc.Refresh();
                if (proc.MainWindowHandle != IntPtr.Zero)
                {
                    Log($"Знайдено запущений {exeNameWithoutExt}.");
                    return proc.MainWindowHandle;
                }
            }

            string exePath = FindExePath(exeNameWithoutExt + ".exe");
            if (exePath == null)
                throw new FileNotFoundException($"Не знайдено {exeNameWithoutExt}.exe");

            Log($"Запускаємо {exeNameWithoutExt}...");
            proc = Process.Start(exePath);
            if (proc == null)
                throw new Exception($"Не вдалося запустити {exeNameWithoutExt}");

            for (int i = 0; i < 50; i++)
            {
                System.Threading.Thread.Sleep(100);
                proc.Refresh();
                if (proc.MainWindowHandle != IntPtr.Zero)
                    return proc.MainWindowHandle;
            }

            throw new Exception($"Вікно {exeNameWithoutExt} не з'явилося вчасно.");
        }

        private string FindExePath(string fileName)
        {
            string local = Path.Combine(Application.StartupPath, fileName);
            if (File.Exists(local))
                return local;

            DirectoryInfo dir = new DirectoryInfo(Application.StartupPath);
            for (int i = 0; i < 5 && dir != null; i++)
            {
                string[] found = Directory.GetFiles(dir.FullName, fileName, SearchOption.AllDirectories);
                foreach (string f in found)
                {
                    if (f.Contains("\\bin\\"))
                        return f;
                }
                dir = dir.Parent;
            }
            return null;
        }

        private void ArrangeWindows()
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            int topHeight = area.Height / 3;
            int bottomY = area.Top + topHeight;
            int bottomHeight = area.Height - topHeight;
            int halfWidth = area.Width / 2;

            Location = new Point(area.Left, area.Top);
            Size = new Size(area.Width, topHeight);

            if (hwnd2 != IntPtr.Zero)
                MoveWindow(hwnd2, area.Left, bottomY, halfWidth, bottomHeight, true);

            if (hwnd3 != IntPtr.Zero)
                MoveWindow(hwnd3, area.Left + halfWidth, bottomY, area.Width - halfWidth, bottomHeight, true);
        }

        private void SendText(IntPtr targetHwnd, IntPtr senderHwnd, string text)
        {
            byte[] bytes = Encoding.Unicode.GetBytes(text + "\0");
            IntPtr ptr = Marshal.AllocHGlobal(bytes.Length);
            try
            {
                Marshal.Copy(bytes, 0, ptr, bytes.Length);
                COPYDATASTRUCT cds = new COPYDATASTRUCT
                {
                    dwData = IntPtr.Zero,
                    cbData = bytes.Length,
                    lpData = ptr
                };
                SendMessage(targetHwnd, WM_COPYDATA, senderHwnd, ref cds);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == MSG_DATA_READY && state == State.WaitingObject2)
            {
                Log("Object2 -> Lab6: дані записано в буфер обміну.");
                state = State.WaitingObject3;
                Log("Lab6 -> Object3: будувати графік.");
                PostMessage(hwnd3, MSG_DRAW, Handle, IntPtr.Zero);
                return;
            }

            if (m.Msg == MSG_DRAW_DONE && state == State.WaitingObject3)
            {
                Log("Object3 -> Lab6: графік побудовано.");
                ArrangeWindows();
                state = State.Idle;
                return;
            }

            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            CloseChild(ref proc2, hwnd2);
            CloseChild(ref proc3, hwnd3);
            base.OnFormClosing(e);
        }

        private void CloseChild(ref Process proc, IntPtr hwnd)
        {
            try
            {
                if (hwnd != IntPtr.Zero)
                    PostMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);

                if (proc != null && !proc.HasExited)
                {
                    if (!proc.WaitForExit(1000))
                        proc.Kill();
                }
            }
            catch { }
        }
    }

    public class ParamsDialog : Form
    {
        private TextBox txtN, txtXMin, txtXMax, txtYMin, txtYMax;

        public int NPoint { get; private set; }
        public int XMin { get; private set; }
        public int XMax { get; private set; }
        public int YMin { get; private set; }
        public int YMax { get; private set; }

        public ParamsDialog()
        {
            Text = "Введення параметрів";
            Size = new Size(280, 250);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            txtN = AddInput("nPoint:", "15", 15);
            txtXMin = AddInput("xMin:", "-10", 45);
            txtXMax = AddInput("xMax:", "10", 75);
            txtYMin = AddInput("yMin:", "-10", 105);
            txtYMax = AddInput("yMax:", "10", 135);

            Button btnOk = new Button { Text = "Так", Location = new Point(40, 175), Size = new Size(80, 28) };
            Button btnCancel = new Button { Text = "Відміна", Location = new Point(140, 175), Size = new Size(80, 28), DialogResult = DialogResult.Cancel };

            btnOk.Click += BtnOk_Click;

            Controls.Add(btnOk);
            Controls.Add(btnCancel);
            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }

        private TextBox AddInput(string label, string defVal, int top)
        {
            Controls.Add(new Label { Text = label, Location = new Point(20, top + 3), Size = new Size(90, 20) });
            TextBox tb = new TextBox { Text = defVal, Location = new Point(120, top), Size = new Size(110, 22) };
            Controls.Add(tb);
            return tb;
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtN.Text, out int n) || n <= 0 ||
                !int.TryParse(txtXMin.Text, out int x1) || !int.TryParse(txtXMax.Text, out int x2) ||
                !int.TryParse(txtYMin.Text, out int y1) || !int.TryParse(txtYMax.Text, out int y2))
            {
                MessageBox.Show("Введіть коректні цілі числа (nPoint > 0).");
                return;
            }

            if (x1 > x2 || y1 > y2)
            {
                MessageBox.Show("Мінімум не може бути більшим за максимум.");
                return;
            }

            NPoint = n;
            XMin = x1;
            XMax = x2;
            YMin = y1;
            YMax = y2;
            DialogResult = DialogResult.OK;
        }
    }
}
