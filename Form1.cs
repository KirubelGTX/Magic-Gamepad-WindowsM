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
        private static IXbox360Controller _xbox360Controller1;
        private static IXbox360Controller _xbox360Controller2;
        private static IXbox360Controller _xbox360Controller3;
        private static IXbox360Controller _xbox360Controller4;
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

            // Dispose InputSimulator
        }

        private void DisposeViGEm()
        {
            try
            {
                _xbox360Controller1?.Disconnect();
                _xbox360Controller2?.Disconnect();
                _xbox360Controller3?.Disconnect();
                _xbox360Controller4.Disconnect();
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
                /*_client = new ViGEmClient();
                _xbox360Controller1 = TryConnectController(_client, "Player 1");
                _xbox360Controller2 = TryConnectController(_client, "Player 2");
                _xbox360Controller3 = TryConnectController(_client, "Player 3");
                _xbox360Controller4 = TryConnectController(_client, "Player 4");*/

                _client = new ViGEmClient();

                _xbox360Controller1 = _client.CreateXbox360Controller();
                TryConnectController(_xbox360Controller1, "Player 1");

                _xbox360Controller2 = _client.CreateXbox360Controller();
                TryConnectController(_xbox360Controller2, "Player 2");

                _xbox360Controller3 = _client.CreateXbox360Controller();
                TryConnectController(_xbox360Controller3, "Player 3");

                _xbox360Controller4 = _client.CreateXbox360Controller();
                TryConnectController(_xbox360Controller4, "Player 4");

            }
            catch (VigemBusNotFoundException)
            {
                //Debug.WriteLine($"ViGEmBus not found: {ex.Message}");
                // Handle the exception, e.g., inform the user, disable functionality, etc.
                MessageBox.Show("ViGEmBus not found. Please reinstall the the application or ViGEmBus driver and restart the application.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(0);
            }
        }
        private void TryConnectController(IXbox360Controller controller, string playerName)
        {
            int retryCount = 0;
            const int maxRetries = 3;
            bool connected = false;

            while (!connected && retryCount < maxRetries)
            {
                try
                {
                    controller.Connect();
                    Debug.WriteLine($"{playerName} controller connected.");
                    connected = true;
                }
                catch (Win32Exception ex)
                {
                    retryCount++;
                    Debug.WriteLine($"Win32 exception occurred: {ex.Message}. Retrying ({retryCount}/{maxRetries})...");
                    Thread.Sleep(1000); // Optional: wait for a second before retrying
                    //controller.Disconnect();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"An unexpected error occurred while connecting {playerName} controller: {ex.Message}");
                    break;
                }
            }

            if (!connected)
            {
                Debug.WriteLine($"Failed to connect {playerName} controller after {maxRetries} attempts.");
            }
        }
        /*private IXbox360Controller TryConnectController(ViGEmClient client, string playerName)
        {
            int retryCount = 0;
            const int maxRetries = 3;

            while (retryCount < maxRetries)
            {
                IXbox360Controller controller = null;
                try
                {
                    controller = client.CreateXbox360Controller();
                    controller.Connect();
                    Debug.WriteLine($"{playerName} controller connected.");
                    return controller; // Success
                }
                catch (Win32Exception ex)
                {
                    retryCount++;
                    Console.WriteLine($"[Retry {retryCount}] Win32Exception for {playerName}: {ex.Message}");
                    Thread.Sleep(300);
                    controller?.Disconnect();
                    (controller as IDisposable)?.Dispose();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Unexpected error for {playerName}: {ex.Message}");
                    break;
                }
            }

            Debug.WriteLine($"❌ Failed to connect {playerName} controller after {maxRetries} attempts.");
            return null;
        }*/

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
        private class ControllerQueue
        {
            public readonly ConcurrentQueue<string> Queue = new ConcurrentQueue<string>();
            public bool IsProcessing = false;
            public readonly object LockObj = new object();
        }

        private readonly Dictionary<object, ControllerQueue> controllerQueues = new Dictionary<object, ControllerQueue>();
        private readonly object queuesLock = new object();
        private void MessageReceived(object sender, string message)
        {
            ControllerQueue queue;

            lock (queuesLock)
            {
                if (!controllerQueues.TryGetValue(sender, out queue))
                {
                    queue = new ControllerQueue();
                    controllerQueues[sender] = queue;
                }
            }

            queue.Queue.Enqueue(message);
            ProcessControllerQueue(queue);
        }
        private void ProcessControllerQueue(ControllerQueue controllerQueue)
        {
            lock (controllerQueue.LockObj)
            {
                if (controllerQueue.IsProcessing) return;
                controllerQueue.IsProcessing = true;
            }

            Task.Run(() =>
            {
                while (controllerQueue.Queue.TryDequeue(out var msg))
                {
                    ExecuteMsg(msg); // or await if async
                }

                lock (controllerQueue.LockObj)
                {
                    controllerQueue.IsProcessing = false;
                }
            });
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
            ResetController(_xbox360Controller1);
            ResetController(_xbox360Controller2);
            ResetController(_xbox360Controller3);
            ResetController(_xbox360Controller4);
        }
        private static void ResetController(IXbox360Controller controller)
        {
            // Reset axis values
            controller.SetAxisValue(Xbox360Axis.LeftThumbX, 0);
            controller.SetAxisValue(Xbox360Axis.LeftThumbY, 0);
            controller.SetAxisValue(Xbox360Axis.RightThumbX, 0);
            controller.SetAxisValue(Xbox360Axis.RightThumbY, 0);

            // Reset slider values
            controller.SetSliderValue(Xbox360Slider.LeftTrigger, 0);
            controller.SetSliderValue(Xbox360Slider.RightTrigger, 0);

            // Reset button states
            controller.SetButtonState(Xbox360Button.A, false);
            controller.SetButtonState(Xbox360Button.B, false);
            controller.SetButtonState(Xbox360Button.X, false);
            controller.SetButtonState(Xbox360Button.Y, false);
            controller.SetButtonState(Xbox360Button.LeftShoulder, false);
            controller.SetButtonState(Xbox360Button.RightShoulder, false);
            controller.SetButtonState(Xbox360Button.LeftThumb, false);
            controller.SetButtonState(Xbox360Button.RightThumb, false);
            controller.SetButtonState(Xbox360Button.Up, false);
            controller.SetButtonState(Xbox360Button.Down, false);
            controller.SetButtonState(Xbox360Button.Left, false);
            controller.SetButtonState(Xbox360Button.Right, false);

            // If you have additional buttons like Xbox360Button.Guide, reset its state here if needed
            // controller.SetButtonState(Xbox360Button.Guide, false);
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
            //Debug.WriteLine(input);
            var match = messagePattern.Match(input);

            if (match.Success)
            {
                int LstickX = int.Parse(match.Groups[1].Value);
                int LstickY = int.Parse(match.Groups[2].Value);
                int RstickX = int.Parse(match.Groups[3].Value);
                int RstickY = int.Parse(match.Groups[4].Value);
                int Rt = int.Parse(match.Groups[10].Value);
                int Lt = int.Parse(match.Groups[9].Value);

                /*Debug.WriteLine("Lstick: " + LstickX + ", " + LstickY);
                Debug.WriteLine("Rstick: " + RstickX + ", " + RstickY);
                Debug.WriteLine("Rt:"+Rt);*/
                controller.SetAxisValue(Xbox360Axis.LeftThumbY, (short)LstickX);
                controller.SetAxisValue(Xbox360Axis.LeftThumbX, (short)LstickY);
                controller.SetAxisValue(Xbox360Axis.RightThumbY, (short)RstickX);
                controller.SetAxisValue(Xbox360Axis.RightThumbX, (short)RstickY);
                controller.SetSliderValue(Xbox360Slider.LeftTrigger, (byte)Lt);
                controller.SetSliderValue(Xbox360Slider.RightTrigger, (byte)Rt);

                // Set button states
                controller.SetButtonState(Xbox360Button.A, int.Parse(match.Groups[5].Value) != 0);
                controller.SetButtonState(Xbox360Button.X, int.Parse(match.Groups[6].Value) != 0);
                controller.SetButtonState(Xbox360Button.B, int.Parse(match.Groups[7].Value) != 0);
                controller.SetButtonState(Xbox360Button.Y, int.Parse(match.Groups[8].Value) != 0);
                controller.SetButtonState(Xbox360Button.LeftShoulder, int.Parse(match.Groups[11].Value) != 0);
                controller.SetButtonState(Xbox360Button.RightShoulder, int.Parse(match.Groups[12].Value) != 0);
                controller.SetButtonState(Xbox360Button.LeftThumb, int.Parse(match.Groups[13].Value) != 0);
                controller.SetButtonState(Xbox360Button.RightThumb, int.Parse(match.Groups[14].Value) != 0);
                controller.SetButtonState(Xbox360Button.Up, int.Parse(match.Groups[15].Value) != 0);
                controller.SetButtonState(Xbox360Button.Down, int.Parse(match.Groups[16].Value) != 0);
                controller.SetButtonState(Xbox360Button.Left, int.Parse(match.Groups[17].Value) != 0);
                controller.SetButtonState(Xbox360Button.Right, int.Parse(match.Groups[18].Value) != 0);
                controller.SetButtonState(Xbox360Button.Start, int.Parse(match.Groups[19].Value) != 0);
                controller.SetButtonState(Xbox360Button.Back, int.Parse(match.Groups[20].Value) != 0);
                controller.SetButtonState(Xbox360Button.Guide, int.Parse(match.Groups[21].Value) != 0);
            }
            else
            {
                //Debug.WriteLine(input);
                //Debug.WriteLine("Input string format is incorrect.");
            }
        }



        private void ExecuteMsg(string message)
        {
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
                    else if (message.StartsWith("p1"))
                    {
                        EmulateGamepad(_xbox360Controller1, message.Substring(2));
                    }
                    else if (message.StartsWith("p2"))
                    {
                        EmulateGamepad(_xbox360Controller2, message.Substring(2));
                    }
                    else if (message.StartsWith("p3"))
                    {
                        EmulateGamepad(_xbox360Controller3, message.Substring(2));
                    }
                    else if (message.StartsWith("p4"))
                    {
                        EmulateGamepad(_xbox360Controller4, message.Substring(2));
                    }
                    else
                    {
                        Debug.WriteLine(message);
                    }
                    break;
            }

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
            return Regex.IsMatch(message, @"^\s*-?\d+\s*,\s*-?\d+\s*$");
        }

        private bool IsScrollFormat(string message)
        {
            return Regex.IsMatch(message, @"^[hv],\s*-?\d+\s*$");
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
