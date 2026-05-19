using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Exceptions;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using WebSocketSharp;
using WebSocketSharp.Server;
using WindowsInput;
using WindowsInput.Native;
using System.Management;
using System.Windows.Forms;
using System.Collections.Concurrent;

namespace Magic_Gamepad
{
    public partial class Form1 : Form
    {
        private ViGEmClient _client;
        private static IXbox360Controller[] _controllers = new IXbox360Controller[4];
        private WebSocketServer _server;
        private UdpServer udpServer;
        private BluetoothServer bluetoothServer;
        private int port = 8765;
        private int upd_port = 8766;
        private InputSimulator _inputSimulator;
        private static readonly Regex messagePattern = new Regex(@"Lstick: (-?\d+), (-?\d+) \| Rstick: (-?\d+), (-?\d+)\s*\|\s*Buttons:\s*\[(\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), (\d+)\]", RegexOptions.Compiled);
        public static readonly object usersLock = new object();
        public static HashSet<string> connectedUsers = new HashSet<string>();
        public Form1()
        {
            InitializeComponent();
            InitializeControllers();
            _inputSimulator = new InputSimulator();
            NetworkChange.NetworkAddressChanged += NetworkChange_NetworkAddressChanged;
            this.FormClosing += Form1_FormClosing;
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
                _server.AddWebSocketService("/", () => new MediaControllerBehavior(this.labelStatus));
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

                for (int i = 0; i < 4; i++)
                {
                    _controllers[i] = _client.CreateXbox360Controller();
                    _controllers[i].AutoSubmitReport = false;
                    TryConnectController(i, $"Player {i + 1}");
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
        private void TryConnectController(int index, string playerName)
        {
            int retryCount = 0;
            const int maxRetries = 3;

            while (retryCount < maxRetries)
            {
                try
                {
                    _controllers[index].Connect();
                    Debug.WriteLine($"{playerName} controller connected. controller: {index}");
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
                        Debug.WriteLine($"{playerName} connected (code 0 quirk). controller: {index}");
                        return;
                    }

                    retryCount++;
                    Debug.WriteLine($"Win32 error {ex.NativeErrorCode}: {ex.Message}. Retrying ({retryCount}/{maxRetries})...");

                    // Discard the potentially ghost-creating object entirely
                    try { _controllers[index].Disconnect(); } catch { }

                    // Recreate fresh — new object = new registration = no ghost carryover
                    _controllers[index] = _client.CreateXbox360Controller();
                    _controllers[index].AutoSubmitReport = false;

                    Thread.Sleep(1000);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Unexpected error connecting {playerName}: {ex.Message}");
                    return;
                }
            }

            Debug.WriteLine($"Failed to connect {playerName} after {maxRetries} attempts.");
        }

        private void InitializeBtServer()
        {
            try
            {
                bluetoothServer = new BluetoothServer(this.labelStatus);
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

            ExecuteMsg(message);
        }
        private void Form1_Load(object sender, EventArgs e)
        {
            ManagementEventWatcher watcher = new ManagementEventWatcher();
            WqlEventQuery query = new WqlEventQuery(
                "__InstanceModificationEvent",
                new TimeSpan(0, 0, 2),
                "TargetInstance ISA 'Win32_NetworkAdapter' AND TargetInstance.Name LIKE '%Bluetooth%'"
            );
            watcher.EventArrived += new EventArrivedEventHandler(BluetoothStatusChanged);
            watcher.Query = query;
            watcher.Start();

            InitializeBtServer();
            InitializeWebSocketServerWithUdp();

        }
        private void BluetoothStatusChanged(object sender, EventArrivedEventArgs e)
        {
            var instance = (ManagementBaseObject)e.NewEvent["TargetInstance"];
            var netEnabled = instance["NetEnabled"];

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
        public static void ResetControllers()
        {
            foreach (var controller in _controllers)
                ResetController(controller);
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
        public static VirtualKeyCode CharToVKey(char character)
        {
            switch (char.ToUpper(character))
            {
                case 'A': return VirtualKeyCode.VK_A;
                case 'B': return VirtualKeyCode.VK_B;
                case 'C': return VirtualKeyCode.VK_C;
                case 'D': return VirtualKeyCode.VK_D;
                case 'E': return VirtualKeyCode.VK_E;
                case 'F': return VirtualKeyCode.VK_F;
                case 'G': return VirtualKeyCode.VK_G;
                case 'H': return VirtualKeyCode.VK_H;
                case 'I': return VirtualKeyCode.VK_I;
                case 'J': return VirtualKeyCode.VK_J;
                case 'K': return VirtualKeyCode.VK_K;
                case 'L': return VirtualKeyCode.VK_L;
                case 'M': return VirtualKeyCode.VK_M;
                case 'N': return VirtualKeyCode.VK_N;
                case 'O': return VirtualKeyCode.VK_O;
                case 'P': return VirtualKeyCode.VK_P;
                case 'Q': return VirtualKeyCode.VK_Q;
                case 'R': return VirtualKeyCode.VK_R;
                case 'S': return VirtualKeyCode.VK_S;
                case 'T': return VirtualKeyCode.VK_T;
                case 'U': return VirtualKeyCode.VK_U;
                case 'V': return VirtualKeyCode.VK_V;
                case 'W': return VirtualKeyCode.VK_W;
                case 'X': return VirtualKeyCode.VK_X;
                case 'Y': return VirtualKeyCode.VK_Y;
                case 'Z': return VirtualKeyCode.VK_Z;
                case '0': return VirtualKeyCode.VK_0;
                case '1': return VirtualKeyCode.VK_1;
                case '2': return VirtualKeyCode.VK_2;
                case '3': return VirtualKeyCode.VK_3;
                case '4': return VirtualKeyCode.VK_4;
                case '5': return VirtualKeyCode.VK_5;
                case '6': return VirtualKeyCode.VK_6;
                case '7': return VirtualKeyCode.VK_7;
                case '8': return VirtualKeyCode.VK_8;
                case '9': return VirtualKeyCode.VK_9;
                default: throw new ArgumentException("Character not supported");
            }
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
            switch (message)
            {
                case "enter_up":
                    _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.RETURN);
                    break;
                case "enter_down":
                    _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.RETURN);
                    break;
                case "tab_down":
                    _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.TAB);
                    break;
                case "tab_up":
                    _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.TAB);
                    break;
                case "left_arrow_down":
                    _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.LEFT);
                    break;
                case "left_arrow_up":
                    _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.LEFT);
                    break;
                case "right_arrow_down":
                    _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.RIGHT);
                    break;
                case "right_arrow_up":
                    _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.RIGHT);
                    break;
                case "backspace_down":
                    _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.BACK);
                    break;
                case "backspace_up":
                    _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.BACK);
                    break;
                case "ctrl_down":
                    _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.CONTROL);
                    break;
                case "ctrl_up":
                    _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.CONTROL);
                    break;
                case "alt_down":
                    _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.LMENU); // MENU is the VirtualKeyCode for Alt
                    break;
                case "alt_up":
                    _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.LMENU);
                    break;
                case "delete_down":
                    _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.DELETE);
                    break;
                case "delete_up":
                    _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.DELETE);
                    break;
                case "win_up":
                    _inputSimulator.Keyboard.KeyUp(VirtualKeyCode.LWIN);
                    break;
                case "win_down":
                    _inputSimulator.Keyboard.KeyDown(VirtualKeyCode.LWIN);
                    break;
                case "down":
                    _inputSimulator.Keyboard.KeyPress(VirtualKeyCode.VOLUME_DOWN);
                    break;
                case "up":
                    _inputSimulator.Keyboard.KeyPress(VirtualKeyCode.VOLUME_UP);
                    break;
                case "play":
                    _inputSimulator.Keyboard.KeyPress(VirtualKeyCode.MEDIA_PLAY_PAUSE);
                    break;
                case "lmb":
                    _inputSimulator.Mouse.LeftButtonClick();
                    break;
                case "rmb":
                    _inputSimulator.Mouse.RightButtonClick();
                    break;
                case "mousedown":
                    _inputSimulator.Mouse.LeftButtonDown();
                    break;
                case "mouseup":
                    _inputSimulator.Mouse.LeftButtonUp();
                    break;
                case "mmb":
                    // Simulate middle mouse button down
                    mouse_event(0x0020, 0, 0, 0, UIntPtr.Zero);

                    // Simulate middle mouse button up
                    mouse_event(0x0040, 0, 0, 0, UIntPtr.Zero);
                    break;
                default:
                    if (message.StartsWith("k3y"))
                    {
                        string textToType = message.Substring(3);

                        // Check if there is any content to type
                        if (!string.IsNullOrEmpty(textToType))
                        {
                            string[] lines = textToType.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

                            foreach (string line in lines)
                            {
                                Debug.WriteLine("(" + line.Trim() + ")");
                                if (line.Length > 1 || (line.Length == 1 && char.IsUpper(line[0])))
                                {
                                    // Simulate typing each line
                                    _inputSimulator.Keyboard.TextEntry(line.Trim());
                                }
                                else
                                {
                                    _inputSimulator.Keyboard.KeyPress(CharToVKey(line[0]));
                                }

                                if (lines.Length > 1)
                                {
                                    // Simulate pressing Enter (new line)
                                    _inputSimulator.Keyboard.KeyPress(VirtualKeyCode.RETURN);
                                }
                            }
                        }
                        else
                        {
                            Debug.WriteLine("No valid content to type.");
                        }
                    }
                    else if (IsXYFormat(message))
                    {
                        ReadMouseMessage(message);
                    }
                    else if (IsScrollFormat(message))
                    {
                        ScrollMouseFromMessage(message, 2);
                    }
                    else if (message.Length >= 2 && message[0] == 'p' && char.IsDigit(message[1]))
                    {
                        int playerIndex = message[1] - '1'; // '1'→0, '2'→1, '3'→2, '4'→3
                        if (playerIndex >= 0 && playerIndex < _controllers.Length)
                            EmulateGamepad(_controllers[playerIndex], message.Substring(2));
                    }
                    else
                    {
                        Debug.WriteLine(message);
                    }
                    break;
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
        [DllImport("User32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        internal static extern bool GetCursorPos(ref Win32Point pt);

        // Import necessary Windows API functions
        [DllImport("user32.dll", SetLastError = true)]
        private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

        public struct Win32Point
        {
            public int X;
            public int Y;
        }

        public static Point GetMousePosition()
        {
            var w32Mouse = new Win32Point();
            GetCursorPos(ref w32Mouse);

            return new Point(w32Mouse.X, w32Mouse.Y);
        }
        void moveRelatively(int relativeX, int relativeY, float sensitivity)
        {
            Point mousePosition = GetMousePosition();
            double curX = mousePosition.X;
            double curY = mousePosition.Y;
            int moveX = (int)(curX + (/*ratio*/sensitivity * relativeX));
            int moveY = (int)(curY + (/*ratio*/sensitivity * relativeY));
            moveX = moveX < 0 ? 0 : moveX;
            moveY = moveY < 0 ? 0 : moveY;
            SetCursorPos(moveX, moveY);
        }
        private void ReadMouseMessage(string message)
        {
            var parts = message.Split(',');

            if (parts.Length < 2)
                return;

            int x = int.Parse(parts[0].Trim());
            int y = int.Parse(parts[1].Trim());

            moveRelatively(x, y, 2);
        }

        private void ScrollMouseFromMessage(string message, int speed)
        {
            var parts = message.Split(',');
            int amount = int.Parse(parts[1].Trim()) * speed;

            if (parts[0] == "v")
            {
                _inputSimulator.Mouse.VerticalScroll(amount / 9);
            }
            else if (parts[0] == "h")
            {
                _inputSimulator.Mouse.HorizontalScroll(amount / 9);
            }
        }

        private bool IsXYFormat(string message)
        {
            return Regex.IsMatch(message, @"^\s*-?\d+\s*,\s*-?\d+\s*$", RegexOptions.Compiled);
        }

        private bool IsScrollFormat(string message)
        {
            return Regex.IsMatch(message, @"^[hv],\s*-?\d+\s*$", RegexOptions.Compiled);
        }
    }

    internal class MediaControllerBehavior : WebSocketBehavior
    {
        private Label _label;
        private string _userKey;// each user will have seperate user key since it is not static and new object is created for each connection.

        public MediaControllerBehavior(Label label)
        {
            _label = label;
        }

        protected override void OnOpen()
        {
            _userKey = Context.UserEndPoint.ToString(); // Store the user key here
            lock (Form1.usersLock)
            {
                Form1.connectedUsers.Add(_userKey);
                Debug.WriteLine($"New user connected: {_userKey}. Total users: {Form1.connectedUsers.Count}");
            }

            _label.Invoke(new Action(() => _label.Text = $"Connected({Form1.connectedUsers.Count})"));
        }

        protected override void OnClose(CloseEventArgs e)
        {
            lock (Form1.usersLock)
            {
                if (Form1.connectedUsers.Contains(_userKey))
                {
                    Form1.connectedUsers.Remove(_userKey);
                    Debug.WriteLine($"User disconnected: {_userKey}. Total users: {Form1.connectedUsers.Count}");
                }
            }

            _label.Invoke(new Action(() =>
            {
                _label.Text = Form1.connectedUsers.Count == 0 ? "Disconnected" : $"Connected({Form1.connectedUsers.Count})";
            }));
            Form1.ResetControllers();
        }
    }

}
