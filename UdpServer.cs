using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Diagnostics;

public class UdpServer
{
    private UdpClient _udpClient;
    private int _port;
    private IPEndPoint _localEndPoint;
    private Thread _receiveThread;
    private bool _isRunning;

    public event EventHandler<string> MessageReceived;

    public UdpServer(int port)
    {
        _port = port;
    }

    public void Start()
    {
        _localEndPoint = new IPEndPoint(IPAddress.Any, _port);
        _udpClient = new UdpClient(_localEndPoint);

        Debug.WriteLine($"UDP server started on port {_port}");

        _isRunning = true;
        _receiveThread = new Thread(ReceiveMessages);
        _receiveThread.Start();
    }

    public void Stop()
    {
        _isRunning = false;
        if (_udpClient != null)
        {
            _udpClient.Close();
        }
        Debug.WriteLine("UDP server stopped.");
    }

    private void ReceiveMessages()
    {
        while (_isRunning)
        {
            try
            {
                IPEndPoint senderEndPoint = new IPEndPoint(IPAddress.Any, 0); // temp holder
                byte[] data = _udpClient.Receive(ref senderEndPoint); // sender info goes here
                string message = Encoding.UTF8.GetString(data);
                string senderIp = senderEndPoint.Address.ToString();
                OnMessageReceived(message, senderIp); // pass it along
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error receiving UDP message: {ex.Message}");
            }
        }
    }

    protected virtual void OnMessageReceived(string message, string senderIp)
    {
        MessageReceived?.Invoke(senderIp, message);
    }
}