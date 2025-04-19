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

        public event EventHandler<string> MessageReceived;

        public BluetoothServer(Label label)
        {
            _label = label;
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
            }
            try
            {
                _bluetoothListener.Stop();
            }
            catch { }
            Debug.WriteLine("Bluetooth server stopped.");

            lock (Form1.usersLock)
            {
                Form1.users = 0;
                _label?.Invoke(new Action(() => _label.Text = "Disconnected"));
            }
        }

        private void ReceiveMessages()
        {
            while (_isRunning)
            {
                try
                {
                    BluetoothClient client = _bluetoothListener.AcceptBluetoothClient();
                    Debug.WriteLine("Client connected.");

                    lock (Form1.usersLock)
                    {
                        Form1.users++;
                        _label?.Invoke(new Action(() => _label.Text = $"Connected ({Form1.users})"));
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
            Debug.WriteLine("Client disconnected.");
            if (_clientStreams.ContainsKey(client) || _clients.Contains(client))
            {
                lock (Form1.usersLock)
                {
                    Form1.users--;
                    Debug.WriteLine($"User disconnected. Total users: {Form1.users}");

                    if (Form1.users == 0)
                    {
                        _label.Invoke(new Action(() => _label.Text = "Disconnected"));
                    }
                    else
                    {
                        try
                        {
                            _label.Invoke(new Action(() => _label.Text = $"Connected({Form1.users})"));
                        }
                        catch { }
                    }
                }
            }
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
        }

        private void HandleClient(BluetoothClient client)
        {
            NetworkStream stream = _clientStreams[client];
            byte[] buffer = new byte[256];

            while (_isRunning)
            {
                try
                { 
                    int bytesRead = stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead > 0)
                    {
                        string message = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                        if (message == "Disconnect")
                        {
                            SendAcknowledgment(client);
                            HandleDisconnect(client);
                        }
                        else
                        {
                            OnMessageReceived(message);
                            SendAcknowledgment(client);
                        }
                    }
                }
                catch (Exception)
                {
                    HandleDisconnect(client);
                    break;
                }
            }
        }

        private void SendAcknowledgment(BluetoothClient client)
        {
            try
            {
                string ack = "ACK";
                byte[] ackBytes = Encoding.ASCII.GetBytes(ack);
                NetworkStream stream = _clientStreams[client];
                stream.Write(ackBytes, 0, ackBytes.Length);
                stream.Flush();
                Debug.WriteLine("Sent acknowledgment to client.");
            }
            catch (IOException ex)
            {
                Debug.WriteLine("Error sending acknowledgment: " + ex.Message);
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
