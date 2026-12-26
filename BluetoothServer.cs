using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Forms;
using InTheHand.Net.Bluetooth;
using InTheHand.Net.Sockets;

namespace Magic_Gamepad
{
    public class BluetoothServer
    {
        private BluetoothListener _bluetoothListener;
        private List<BluetoothClient> _clients = new List<BluetoothClient>();
        private Dictionary<BluetoothClient, NetworkStream> _clientStreams = new Dictionary<BluetoothClient, NetworkStream>();
        private bool _isRunning;
        private Thread _acceptThread;
        private Label _label;
        private Label _labelSub;
        private Dictionary<BluetoothClient, string> _clientKeys = new Dictionary<BluetoothClient, string>();
        public event EventHandler<string> MessageReceived;

        public BluetoothServer(Label label, Label labelSub)
        {
            _label = label;
            _labelSub = labelSub;
        }

        public void Start()
        {
            if (_isRunning)
            {
                return;
            }
            string macAddress = GetBluetoothMacAddress();
            Debug.WriteLine("Bluetooth Server MAC Address: " + macAddress);

            _bluetoothListener = new BluetoothListener(BluetoothService.SerialPort);
            _bluetoothListener.Start();

            Debug.WriteLine("Bluetooth server started. Waiting for connections...");

            _isRunning = true;
            _acceptThread = new Thread(ReceiveMessages);
            _acceptThread.Start();
        }
        public void Stop()
        {
            _isRunning = false;

            foreach (var client in _clients.ToList())
            {
                try
                {
                    _clientStreams[client].Close();
                    client.Close();
                }
                catch { }
                Form1.Release(client);
            }

            try
            {
                _bluetoothListener.Stop();
            }
            catch { }

            Debug.WriteLine("Bluetooth server stopped.");

            lock (Form1.usersLock)
            {
                Form1.connectedUsers.Clear();
                _label?.Invoke(new Action(() => _label.Text = "Disconnected"));
                _labelSub?.Invoke(new Action(() => _labelSub.Text = "Waiting for a device to connect..."));
            }
        }
        // SendToAll: writes one line to every Bluetooth phone, calls NetworkStream.Write.
        public void SendToAll(string message)
        {
            byte[] data = Encoding.ASCII.GetBytes(message + "\n");
            try
            {
                foreach (var stream in _clientStreams.Values.ToList())
                    stream.Write(data, 0, data.Length);
            }
            catch (Exception ex) { Debug.WriteLine($"Rumble Bluetooth send failed: {ex.Message}"); }
        }
        private void ReceiveMessages()
        {
            while (_isRunning)
            {
                try
                {
                    BluetoothClient client = _bluetoothListener.AcceptBluetoothClient();
                    if (!Form1.TryClaim(client))
                    {
                        client.Close();
                        continue;
                    }
                    string clientKey = client.Client.RemoteEndPoint.ToString();
                    _clientKeys[client] = clientKey;

                    Debug.WriteLine("Client connected: " + clientKey);

                    lock (Form1.usersLock)
                    {
                        Form1.connectedUsers.Add(clientKey);
                        _label?.Invoke(new Action(() => _label.Text = $"Connected ({Form1.connectedUsers.Count})"));
                        _labelSub?.Invoke(new Action(() => _labelSub.Text = ""));
                    }

                    _clients.Add(client);
                    NetworkStream stream = client.GetStream();
                    _clientStreams.Add(client, stream);

                    Thread clientThread = new Thread(() => HandleClient(client));
                    clientThread.Start();

                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error accepting Bluetooth client: {ex.Message}");
                }
            }
        }
        private void HandleDisconnect(BluetoothClient client)
        {
            string clientKey = _clientKeys.ContainsKey(client) ? _clientKeys[client] : "Unknown";
            Debug.WriteLine("Client disconnected: " + clientKey);

            lock (Form1.usersLock)
            {
                Form1.connectedUsers.Remove(clientKey);

                if (Form1.connectedUsers.Count == 0)
                {
                    _label?.Invoke(new Action(() => _label.Text = "Disconnected"));
                    _labelSub?.Invoke(new Action(() => _labelSub.Text = "Waiting for a device to connect..."));
                }
                else
                {
                    _label?.Invoke(new Action(() => _label.Text = $"Connected ({Form1.connectedUsers.Count})"));
                    _labelSub?.Invoke(new Action(() => _labelSub.Text = ""));
                }
            }

            _clientKeys.Remove(client);

            if (_clientStreams.ContainsKey(client))
            {
                try { _clientStreams[client].Close(); } catch { }
                _clientStreams.Remove(client);
            }

            if (_clients.Contains(client))
            {
                try { client.Close(); } catch { }
                _clients.Remove(client);
            }
            Form1.Release(client);
            Form1.ResetControllersAndKeys();
        }

        private void HandleClient(BluetoothClient client)
        {
            NetworkStream stream = _clientStreams[client];
            StreamReader reader = new StreamReader(stream, Encoding.ASCII);
    
            while (_isRunning)
            {
                try
                {
                    string message = reader.ReadLine(); // reads until \n
                    if (message != null)
                    {
                        OnMessageReceived(message);   
                    }
                    else//comment if something goes wrong
                    {
                        HandleDisconnect(client);
                        break;
                    }
                }
                catch (Exception)
                {
                    HandleDisconnect(client);
                    break;
                }
            }
        }

        protected virtual void OnMessageReceived(string message)
        {
            MessageReceived?.Invoke(this, message);
        }

        private string GetBluetoothMacAddress()
        {
            var radios = BluetoothRadio.AllRadios;
            if (radios != null && radios.Any())
            {
                string mac = radios.First().LocalAddress.ToString();
                return string.Join(":", Enumerable.Range(0, mac.Length / 2)
                                                  .Select(i => mac.Substring(i * 2, 2).ToUpper()));
            }
            return "Bluetooth MAC address not found";
        }
    }
}
