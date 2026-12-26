using AutoUpdaterDotNET;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Exceptions;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using WebSocketSharp;
using WebSocketSharp.Server;

namespace Magic_Gamepad
{
    public partial class Form1 : Form
    {
        private ViGEmClient _client;
        private static IXbox360Controller[] _controllers = new IXbox360Controller[4];
        public static bool singleMode;
        private static object _owner;
        private WebSocketServer _server;
        private UdpServer udpServer;
        private BluetoothServer bluetoothServer;
        private int port = 8765;
        private int upd_port = 8766;
        private static KeyboardMouseHelper _keyboardMouseHelper;
        private static readonly Regex messagePattern = new Regex(@"Lstick: (-?\d+), (-?\d+) \| Rstick: (-?\d+), (-?\d+)\s*\|\s*Buttons:\s*\[(\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+)\]", RegexOptions.Compiled);
        public static readonly object usersLock = new object();
        public static HashSet<string> connectedUsers = new HashSet<string>();
        public static readonly object approvalsLock = new object();
        public static HashSet<string> pendingApprovals = new HashSet<string>();
        private Form _currentApprovalDialog;
        private volatile string _currentApprovalUser;
        private readonly object _approvalDialogLock = new object();
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int attr,
        ref int attrValue,
        int attrSize);


        public Form1()
        {
            InitializeComponent();
            singleMode = ModeDialog.AskSingleMode();
            if (singleMode) _controllers = new IXbox360Controller[1];
            InitializeControllers();
            _keyboardMouseHelper = new KeyboardMouseHelper();
            NetworkChange.NetworkAddressChanged += NetworkChange_NetworkAddressChanged;
            this.FormClosing += Form1_FormClosing;
            this.Shown += Form1_Shown;
        }
        // TryClaim: gives the single slot to who if free, calls nothing.
        public static bool TryClaim(object who)
        {
            lock (usersLock)
            {
                if (!singleMode) return true;
                if (_owner == null) _owner = who;
                return _owner == who;
            }
        }
        // Release: frees the slot if who owns it (always true in multi), calls nothing.
        public static bool Release(object who)
        {
            lock (usersLock)
            {
                if (!singleMode) return true;
                if (_owner != who) return false;
                _owner = null;
                return true;
            }
        }
        // IsTaken: says if the single slot is busy, calls nothing.
        public static bool IsTaken()
        {
            lock (usersLock) return singleMode && _owner != null;
        }
        private void Form1_Shown(object sender, EventArgs e)
        {
            AutoUpdater.ShowSkipButton = false;
            //AutoUpdater.Start("https://technosaurus8.github.io/MagicGamepad/update.xml");
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            TryEnableDarkTitleBar();
        }
        private void TryEnableDarkTitleBar()
        {
            
                IntPtr handle = this.Handle;

                int useDarkMode = 1;

                int result = DwmSetWindowAttribute(
                    handle,
                    20,
                    ref useDarkMode,
                    sizeof(int));

                if (result != 0)
                {
                    DwmSetWindowAttribute(
                        handle,
                        19,
                        ref useDarkMode,
                        sizeof(int));
                }
            
        }
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Stop and dispose WebSocket server
            if (_server != null)
            {
                _server.Stop();
                _server = null;
            }

            // Stop and dispose UDP server
            if (udpServer != null)
            {
                udpServer.Stop();
                udpServer = null;
            }
            if(bluetoothServer != null)
            {
                bluetoothServer.Stop();
                bluetoothServer = null;
            }
            // Dispose ViGEm client and controllers
            DisposeViGEm();
        }

        private void DisposeViGEm()
        {
            try
            {
                foreach (var controller in _controllers)
                    controller?.Disconnect();

                _client?.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error disposing ViGEm resources: {ex.Message}");
            }
        }
        private bool IsPortInUse(int port)
        {
            // Check TCP port
            try
            {
                TcpListener tcpListener = new TcpListener(GetLocalIPAddress(), port);
                tcpListener.Start();
                tcpListener.Stop();
                tcpListener = new TcpListener(System.Net.IPAddress.Any, port);
                tcpListener.Start();
                tcpListener.Stop();
            }
            catch (Exception)
            {
                return true; // TCP port is in use
            }

            // Check UDP port
            try
            {
                IPEndPoint endPoint = new IPEndPoint(System.Net.IPAddress.Any, port);
                UdpClient udpClient = new UdpClient();
                udpClient.Client.Bind(endPoint);
                udpClient.Close();
                udpClient = new UdpClient(port);
                udpClient.Close();

            }
            catch (Exception)
            {
                return true; // UDP port is in use
            }

            return false; // Both TCP and UDP ports are available
        }
        private void InitializeWebSocketServerWithUdp()
        {
            if (!IsPortInUse(port) && !IsPortInUse(upd_port))
            {
                udpServer = new UdpServer(upd_port);
                udpServer.MessageReceived += MessageReceived;
                _server = new WebSocketServer(System.Net.IPAddress.Any, port);
                _server.KeepClean = false;
                _server.AddWebSocketService("/", () => new MagicGamepad(this.labelStatus, this.labelStatusSub, this));
                try
                {
                    _server.Start();
                    udpServer.Start();
                }
                catch (Exception)
                {
                    port++;
                    upd_port++;
                    InitializeWebSocketServerWithUdp();
                }

                string localIP = GetLocalIPAddress().ToString();
                this.labelIP.Invoke(new Action(() => this.labelIP.Text = localIP + ":" + port));

                Debug.WriteLine("WebSocket server started on port: " + port);
            }
            else
            {
                port++;
                upd_port++;
                InitializeWebSocketServerWithUdp();
            }
        }

        private void NetworkChange_NetworkAddressChanged(object sender, EventArgs e)
        {
            try
            {
                _server.Stop();
                udpServer.Stop();// Stop the server on network change
                InitializeWebSocketServerWithUdp();
                Debug.WriteLine("Network address changed. Updating IP address...");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error updating IP address on network change: {ex.Message}");
            }
        }
        private System.Net.IPAddress GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    return ip;
                }
            }
            return null;
            //throw new Exception("No network adapters with an IPv4 address in the system!");
        }

        private void InitializeControllers()
        {
            try
            {
                _client = new ViGEmClient();

                for (int i = 0; i < _controllers.Length; i++)
                {
                    _controllers[i] = _client.CreateXbox360Controller();
                    _controllers[i].AutoSubmitReport = false;
                    TryConnectController(i);
                }
                for (int i = 0; i < _controllers.Length; i++)
                    RumbleSender.Attach(_controllers[i], singleMode ? 0 : i + 1, SendRumble);
                // After all 4 connect, verify slots
                for (int i = 0; i < _controllers.Length; i++)
                {
                    try
                    {
                        int slot = _controllers[i].UserIndex;
                        if (slot != i)
                        {
                            Debug.WriteLine($"Slot mismatch: Player {i + 1} in slot {slot}. Ghost present. Restart app.");
                            /*MessageBox.Show($"Controller slot assignment issue detected. Please restart the app.",
                                "Warning", MessageBoxButtons.OK, MessageBoxIcon.None);*/
                            this.labelControllerIssue.Visible = true;
                            break;
                        }
                    }
                    catch { } // UserIndex not available means not connected
                }
            }
            catch (VigemBusNotFoundException)
            {
                //Debug.WriteLine($"ViGEmBus not found: {ex.Message}");
                // Handle the exception, e.g., inform the user, disable functionality, etc.
                MessageBox.Show("ViGEmBus not found. Please reinstall the the application or ViGEmBus driver and restart the application.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(0);
            }
        }
        // SendRumble: forwards rumble to phones, calls SendWifi and SendToAll.
        private void SendRumble(string message)
        {
            RumbleSender.SendWifi(_server, message);
            bluetoothServer?.SendToAll(message);
        }
        private void TryConnectController(int index)
        {
            int retryCount = 0;
            const int maxRetries = 3;

            while (retryCount < maxRetries)
            {
                try
                {
                    _controllers[index].Connect();
                    Debug.WriteLine($"controller {index} connected.");
                    return; // success
                }
                catch (Win32Exception ex)
                {
                    //The below if block is the solution for Win32Exception that occurs randomly
                    //because it connects successfully despite throwing
                    //used Thread based vigemClient in InitializeControllers method for triggering the exception faster
                    /*
                    Thread vigemThread = new Thread(() =>
                    {
                        try
                        {
                            _client = new ViGEmClient();
                        }
                        catch (VigemBusNotFoundException)
                        {
                            MessageBox.Show("ViGEmBus not found. Please reinstall the application or ViGEmBus driver and restart.",
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            Environment.Exit(0);
                        }
                    });
                    vigemThread.Priority = ThreadPriority.AboveNormal;
                    vigemThread.IsBackground = true;
                    vigemThread.Start();
                    vigemThread.Join();
                    */
                    //used the above code instead of _client = new ViGEmClient(); for triggering the exception faster.
                    if (ex.NativeErrorCode == 0)
                    {
                        // Driver connected successfully despite throwing
                        Debug.WriteLine($"controller: {index} connected (code 0 quirk).");
                        return;
                    }
                    //The above solution mostly fixed it but rarely i got "Win32 error 1008: An attempt was made to reference a token that does not exist. "
                    //but can't trigger it mannualy even when using a threaded approach.
                    retryCount++;
                    Debug.WriteLine($"Win32 error {ex.NativeErrorCode}: {ex.Message}. Retrying ({retryCount}/{maxRetries})... controller: {index}");

                    // Discard the potentially ghost-creating object entirely
                    try { _controllers[index].Disconnect(); } 
                    catch(Exception dex) { Debug.WriteLine($"Disconnect failed: {dex} | controller: {index}");  }
                    Thread.Sleep(1000);
                    // Recreate fresh — new object = new registration = no ghost carryover
                    _controllers[index] = _client.CreateXbox360Controller();
                    _controllers[index].AutoSubmitReport = false;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Unexpected error connecting controller: {index}: {ex.Message}");
                    return;
                }
            }

            Debug.WriteLine($"Failed to connect controller: {index} after {maxRetries} attempts.");
        }

        private void InitializeBtServer()
        {
            try
            {
                bluetoothServer = new BluetoothServer(this.labelStatus, this.labelStatusSub);
                bluetoothServer.MessageReceived += MessageReceived;
                bluetoothServer.Start();
            }
            catch (Exception) 
            {
                Debug.WriteLine("No Bluetooth");
            }
        }
        //Use the below code for benchmarking
        //private long _lastArrivalTick = 0;

        //Message Received is already running in a background thread so removed all thread setup.
        // no need of queue setup because driver communincation is faster than expected so removed it.
        private void MessageReceived(object sender, string message)
        {
            //Use the below code for benchmarking
            // long now = Stopwatch.GetTimestamp();
            // long prev = Interlocked.Exchange(ref _lastArrivalTick, now);
            // if (prev != 0)
            // {
            //     double gapMs = (now - prev) * 1000.0 / Stopwatch.Frequency;
            //     if (gapMs > 0)
            //         Debug.WriteLine($"[ARRIVAL GAP] {gapMs:F3}ms ({1000.0 / gapMs:F1} msg/sec)");
            // }
            if (sender.GetType() == typeof(BluetoothServer))
            {
                ExecuteMsg(message);
            }
            else
            {
                lock (usersLock)
                {
                    if (connectedUsers.Contains((string)sender))
                    {
                        ExecuteMsg(message);
                    }
                }
            }
        }
        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                // the below block is wrapped in try catch because some system with broken WIM
                // or custom stripped version of Windows throws System.Management.ManagementException
                // this might fix the error reported by the user Duck 411.
                ManagementEventWatcher watcher = new ManagementEventWatcher();
                WqlEventQuery query = new WqlEventQuery(
                    "__InstanceModificationEvent",
                    new TimeSpan(0, 0, 2),
                    "TargetInstance ISA 'Win32_NetworkAdapter' AND TargetInstance.Name LIKE '%Bluetooth%'"
                );

                watcher.EventArrived += new EventArrivedEventHandler(BluetoothStatusChanged);
                watcher.Query = query;
                watcher.Start();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Bluetooth watcher unavailable: {ex.Message}");
            }

            InitializeBtServer();
            InitializeWebSocketServerWithUdp();

        }
        public bool ShowApprovalDialog(string deviceName, string userKey)
        {
            using (var form = new Form
            {
                Text = "New Connection",
                Size = new Size(320, 160),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                TopMost = true
            })
            {
                lock (_approvalDialogLock)
                {
                    _currentApprovalDialog = form;
                    _currentApprovalUser = userKey;
                }

                form.FormClosed += (s, e) =>
                {
                    lock (_approvalDialogLock) 
                    {
                        _currentApprovalDialog = null;
                        _currentApprovalUser = null;
                    }
                };

                var label = new Label
                {
                    Text = $"\"{deviceName}\" wants to connect",
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Padding = new Padding(10)
                };

                var btnAllow = new Button
                {
                    Text = "Allow",
                    DialogResult = DialogResult.Yes,
                    Dock = DockStyle.Bottom,
                    Height = 36
                };

                var btnDeny = new Button
                {
                    Text = "Deny",
                    DialogResult = DialogResult.No,
                    Dock = DockStyle.Bottom,
                    Height = 36
                };

                form.Controls.AddRange(new Control[] { label, btnAllow, btnDeny });
                form.AcceptButton = btnAllow;
                form.CancelButton = btnDeny;

                var timer = new System.Windows.Forms.Timer { Interval = 30000 };
                timer.Tick += (s, e) => { timer.Stop(); form.DialogResult = DialogResult.No; };
                timer.Start();

                return form.ShowDialog() == DialogResult.Yes;
            }
        }
        public void CancelPendingApproval(string userKey)
        {
            lock (_approvalDialogLock)
            {
                if (_currentApprovalDialog == null)
                    return;

                if (_currentApprovalUser != userKey)
                    return;


                if (_currentApprovalDialog.InvokeRequired)
                {
                    _currentApprovalDialog.Invoke(new Action(() =>
                    {
                        _currentApprovalDialog.Close();
                    }));
                }
                else
                {
                    _currentApprovalDialog.Close();
                }
            }
        }
        private void BluetoothStatusChanged(object sender, EventArrivedEventArgs e)
        {
            var instance = (ManagementBaseObject)e.NewEvent["TargetInstance"];
            var netEnabled = instance["NetEnabled"];
            //the below logic gives the best result for detecting bluetooth on of state.
            //instead of checking for netEnabled to true.
            if (netEnabled != null)
            {
                if (bluetoothServer != null)
                {
                    bluetoothServer.Start();
                }
            }
            else
            {
                if (bluetoothServer != null)
                {
                    bluetoothServer.Stop();
                }
                Debug.WriteLine("Bt disabled");
            }
        }
        public static void ResetControllersAndKeys()
        {
            foreach (var controller in _controllers)
                ResetController(controller);

            _keyboardMouseHelper.releaseKeys();
        }

        private static void ResetController(IXbox360Controller controller)
        {
            controller.LeftThumbX = 0;
            controller.LeftThumbY = 0;
            controller.RightThumbX = 0;
            controller.RightThumbY = 0;
            controller.LeftTrigger = 0;
            controller.RightTrigger = 0;

            // Reset button states
            controller.ButtonState = 0;
            controller.SubmitReport();
        }
        private void EmulateGamepad(IXbox360Controller controller, string input)
        {
            input = input.Trim();
            var match = messagePattern.Match(input);
            if (!match.Success) return;
            //Client sends Y, X instead of X, Y for Joysticks
            int LstickY = int.Parse(match.Groups[1].Value);
            int LstickX = int.Parse(match.Groups[2].Value);
            int RstickY = int.Parse(match.Groups[3].Value);
            int RstickX = int.Parse(match.Groups[4].Value);
            int Lt = int.Parse(match.Groups[9].Value);
            int Rt = int.Parse(match.Groups[10].Value);

            controller.LeftThumbX = (short)LstickX;
            controller.LeftThumbY = (short)LstickY;
            controller.RightThumbX = (short)RstickX;
            controller.RightThumbY = (short)RstickY;
            controller.LeftTrigger = (byte)Lt;
            controller.RightTrigger = (byte)Rt;
            
            //A ushort is 16 bits, and each bit is one button:
            // |= is like += but for ushort it 
            // buttons = buttons | Xbox360Button.A.Value; is the non shorhand verison.
            ushort buttons = 0;
            if (int.Parse(match.Groups[5].Value) != 0) buttons |= Xbox360Button.A.Value;
            if (int.Parse(match.Groups[6].Value) != 0) buttons |= Xbox360Button.X.Value;
            if (int.Parse(match.Groups[7].Value) != 0) buttons |= Xbox360Button.B.Value;
            if (int.Parse(match.Groups[8].Value) != 0) buttons |= Xbox360Button.Y.Value;
            if (int.Parse(match.Groups[11].Value) != 0) buttons |= Xbox360Button.LeftShoulder.Value;
            if (int.Parse(match.Groups[12].Value) != 0) buttons |= Xbox360Button.RightShoulder.Value;
            if (int.Parse(match.Groups[13].Value) != 0) buttons |= Xbox360Button.LeftThumb.Value;
            if (int.Parse(match.Groups[14].Value) != 0) buttons |= Xbox360Button.RightThumb.Value;
            if (int.Parse(match.Groups[15].Value) != 0) buttons |= Xbox360Button.Up.Value;
            if (int.Parse(match.Groups[16].Value) != 0) buttons |= Xbox360Button.Down.Value;
            if (int.Parse(match.Groups[17].Value) != 0) buttons |= Xbox360Button.Left.Value;
            if (int.Parse(match.Groups[18].Value) != 0) buttons |= Xbox360Button.Right.Value;
            if (int.Parse(match.Groups[19].Value) != 0) buttons |= Xbox360Button.Start.Value;
            if (int.Parse(match.Groups[20].Value) != 0) buttons |= Xbox360Button.Back.Value;
            if (int.Parse(match.Groups[21].Value) != 0) buttons |= Xbox360Button.Guide.Value;

            controller.ButtonState = buttons;
            controller.SubmitReport();
            // The client sends button states as 0 or 1 for each button inside the message string.
            // The regex extracts them into groups e.g. match.Groups[5] = A button state (0 or 1)
            //
            // Instead of calling SetButtonState() 15 times (15 separate driver calls),
            // we build a single ushort where each bit represents one button's state:
            //
            // Bit:  15   14   13   12   11    10     9    8    7    6     5     4      3     2    1    0
            //      [ Y ][ X ][ B ][ A ][---][Guide][RB] [LB] [R3] [L3] [Back][Start][Right][Left][Down][Up]
            //
            // ushort is 16 bits, each bit is independently either 0 (not pressed) or 1 (pressed)
            // It is NOT an array — it is one number whose individual binary digits represent button states
            //
            // Each Xbox360Button.X.Value is a pre-baked ushort with exactly ONE bit set to 1:
            //   Xbox360Button.A.Value     = 0x1000 = 0001 0000 0000 0000  (bit 12)
            //   Xbox360Button.B.Value     = 0x2000 = 0010 0000 0000 0000  (bit 13)
            //   Xbox360Button.Up.Value    = 0x0001 = 0000 0000 0000 0001  (bit 0)
            //   ...and so on for each button
            //
            // We start with buttons = 0, meaning every bit is 0 = every button not pressed:
            //   buttons = 0000 0000 0000 0000
            //
            // For each button we check the group value from the regex:
            //   - Client sent 1 (pressed)  → if condition is true  → |= runs → that button's bit is set to 1
            //   - Client sent 0 (released) → if condition is false → |= skips → bit stays 0
            //
            // |= (bitwise OR assign) only ever turns bits ON, never off:
            //   buttons  = 0000 0000 0000 0000   (nothing pressed yet)
            //   A.Value  = 0001 0000 0000 0000   (bit 12 is 1)
            //   buttons |= A.Value
            //   buttons  = 0001 0000 0000 0000   (bit 12 now on, all others untouched)
            //
            // If both A and Up are pressed:
            //   buttons  = 0000 0000 0000 0000
            //   |= A     = 0001 0000 0000 0000   (bit 12 on)
            //   |= Up    = 0001 0000 0000 0001   (bit 0 on, bit 12 still on)
            //
            // buttons is re-created as 0 every frame so released buttons always go back to 0.
            // If we reused it across frames, released buttons would stay stuck at 1 forever.
            //
            // Finally we write the entire ushort to the controller in ONE assignment
            // and flush everything to the driver in ONE kernel call:
            //   controller.ButtonState = buttons;  // all 15 buttons written at once
            //   controller.SubmitReport();         // single kernel transition (was 21 separate calls before)
        }

        //Use the below code for benchmarking
        // private long _totalMessages = 0;
        // private long _totalExecuteMs = 0;
        // private long _maxExecuteMs = 0;
        private void ExecuteMsg(string message)
        {
            //Use the below code for benchmarking
            // var sw = Stopwatch.StartNew();
            if (_keyboardMouseHelper._commands.TryGetValue(message, out var command))
            {
                command();
            }
            else if (message.StartsWith("k3y"))
            {
                string textToType = message.Substring(3);

                _keyboardMouseHelper.HandleKeyboardTextInput(textToType);
            }
            else if (IsXYFormat(message))
            {
                _keyboardMouseHelper.MoveMouse(message);
            }
            else if (IsScrollFormat(message))
            {
                _keyboardMouseHelper.ScrollMouseFromMessage(message);
            }
            else if (message.Length >= 2 && message[0] == 'p' && char.IsDigit(message[1]))
            {
                int playerIndex = message[1] - '1'; // '1'→0, '2'→1, '3'→2, '4'→3
                if (playerIndex >= 0 && playerIndex < 4)
                    EmulateGamepad(_controllers[singleMode ? 0 : playerIndex], message.Substring(2));
            }
            else
            {
                Debug.WriteLine(message);
            }
            //Use the below code for benchmarking.
            // sw.Stop();
            // long ms = sw.ElapsedMilliseconds;
            // long ticks = sw.ElapsedTicks;

            // Interlocked.Increment(ref _totalMessages);
            // Interlocked.Add(ref _totalExecuteMs, ms);

            // // track max without lock
            // long current = Interlocked.Read(ref _maxExecuteMs);
            // if (ticks > current)
            //     Interlocked.Exchange(ref _maxExecuteMs, ticks);

            // if (_totalMessages % 100 == 0) // print every 100 messages
            // {
            //     long count = _totalMessages;
            //     double avg = (double)_totalExecuteMs / count;
            //     Debug.WriteLine($"[BENCH] msgs={count} | avg={avg:F3}ms | max={_maxExecuteMs}ticks");
            // }

        }

        private static readonly Regex xyRegex = new Regex(@"^\s*-?\d+\s*,\s*-?\d+\s*$", RegexOptions.Compiled);
        private static readonly Regex scrollRegex = new Regex(@"^[hv],\s*-?\d+\s*$", RegexOptions.Compiled);

        // in the previous functions it compiles regex all times now it is compiled only once then check for match only
        private bool IsXYFormat(string message) => xyRegex.IsMatch(message);
        private bool IsScrollFormat(string message) => scrollRegex.IsMatch(message);
    }

    internal class MagicGamepad : WebSocketBehavior
    {
        private Label _label;
        private Label _labelSub;
        private string _userKey;// each user will have seperate user key since it is not static and new object is created for each connection.
        private Form1 _form;

        public MagicGamepad(Label label, Label labelSub, Form1 form)
        {
            _label = label;
            _labelSub = labelSub;
            _form = form;
        }
        protected override void OnMessage(MessageEventArgs e)
        {
            if (!Form1.TryClaim(this))
            {
                try { Send("Rejected"); Sessions.CloseSession(ID); } catch { }
                return;
            }
            lock (Form1.approvalsLock)
            {
                if (Form1.pendingApprovals.Contains(_userKey)) return;
                Form1.pendingApprovals.Add(_userKey);
            }
            // Show approval prompt on UI thread
            bool approved = false;
            _label.Invoke(new Action(() =>
            {
                approved = _form.ShowApprovalDialog(e.Data, _userKey);// e.Data will be device name.
            }));
            if (approved)
            {
                try
                {
                    Send("Approved");
                    // if the send fails for eg:
                    // when the user exits the app while the prompt is not closed or any other reason
                    // the below block wont be executed and will jump to catch block so the user wont be
                    // false added.
                    lock (Form1.usersLock)
                    {
                        Form1.connectedUsers.Add(_userKey);
                        _label.Invoke(new Action(() => _label.Text = $"Connected({Form1.connectedUsers.Count})"));
                        _labelSub.Invoke(new Action(() => _labelSub.Text = ""));
                    }
                }
                catch { }
            }
            else
            {
                try
                {
                    Send("Rejected");
                }
                catch { }

                try
                {
                    Sessions.CloseSession(ID);
                }
                catch { }
                _labelSub.Invoke(new Action(() => _labelSub.Text = ""));
            }
            lock (Form1.approvalsLock)
            {
                Form1.pendingApprovals.Remove(_userKey);
            }
        }
        protected override void OnOpen()
        {
            _userKey = Context.UserEndPoint.Address.ToString(); // Store the user key here
            if (!Form1.IsTaken())
                _labelSub.Invoke(new Action(() => _labelSub.Text = "Approval pending..."));
        }

        protected override void OnClose(CloseEventArgs e)
        {
            if (!Form1.Release(this)) return;
            lock (Form1.approvalsLock)
            {
                if (Form1.pendingApprovals.Contains(_userKey))
                {
                    Form1.pendingApprovals.Remove(_userKey);
                    _form.CancelPendingApproval(_userKey);
                }
            }
            lock (Form1.usersLock)
            {
                if (Form1.connectedUsers.Contains(_userKey))
                {
                    Form1.connectedUsers.Remove(_userKey);
                    Debug.WriteLine($"User disconnected: {_userKey}. Total users: {Form1.connectedUsers.Count}");
                }
                // if dispose check is not added it may crash the app when closing the app.
                // because Form1_FormClosing calls _server.Stop() which triggers OnClose
                if (!_label.IsDisposed) 
                {
                    _label.Invoke(new Action(() =>
                    {
                        _label.Text = Form1.connectedUsers.Count == 0 ? "Disconnected" : $"Connected({Form1.connectedUsers.Count})";
                    }));
                }
                if (!_labelSub.IsDisposed)
                {
                    _labelSub.Invoke(new Action(() => _labelSub.Text = Form1.connectedUsers.Count == 0 ? "Waiting for a device to connect..." : ""));
                } 
            }
            Form1.ResetControllersAndKeys();
        }
    }

}