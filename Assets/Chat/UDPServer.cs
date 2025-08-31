using UnityEngine;
using System.Net;
using System.Net.Sockets;
using UnityEngine.UI;
using System;
using TMPro;

public class UDPServer : MonoBehaviour
{
    private UdpClient udpServer;
    private IPEndPoint remoteEndPoint;
    public TMP_Text receivedMessage;
    public RawImage imageDisplay;
    private string messageClient;
    public bool isServerRunning = false;
    private byte[] pendingImageData;
    private bool hasNewImage = false;

    // Starts the UDP server
    public void StartUdpServer(int port)
    {
        udpServer = new UdpClient(port);
        remoteEndPoint = new IPEndPoint(IPAddress.Any, port);
        Debug.Log("Server started, waiting for connections...");
        udpServer.BeginReceive(ReceiveData, null);
        isServerRunning = true;
    }

    // Receives data from the client
    private void ReceiveData(IAsyncResult result)
    {
        byte[] receiveBytes = udpServer.EndReceive(result, ref remoteEndPoint);

        // Check if it's an image or text message
        if (IsImageData(receiveBytes))
        {
            byte[] imageData = ExtractImageData(receiveBytes);
            DisplayImage(imageData);
        }
        else
        {
            string receiveMessage = System.Text.Encoding.UTF8.GetString(receiveBytes);
            Debug.Log("Received from client: " + receiveMessage);
            messageClient = receiveMessage;
        }

        udpServer.BeginReceive(ReceiveData, null);
    }

    // Checks if the data is image data
    private bool IsImageData(byte[] data)
    {
        return data.Length > 4 && BitConverter.ToInt32(data, 0) == -1;
    }

    // Extracts image data from the received data
    private byte[] ExtractImageData(byte[] data)
    {
        byte[] imageData = new byte[data.Length - 4];
        Array.Copy(data, 4, imageData, 0, imageData.Length);
        return imageData;
    }

    // Displays the received image
    private void DisplayImage(byte[] imageData)
    {
        pendingImageData = imageData;
        hasNewImage = true;
        Debug.Log($"Server received image data of size: {imageData.Length} bytes");
    }

    // Sends a text message to the client
    public void SendData(string message)
    {
        try
        {
            byte[] sendBytes = System.Text.Encoding.UTF8.GetBytes(message);
            udpServer.Send(sendBytes, sendBytes.Length, remoteEndPoint);
            Debug.Log("Sent to client: " + message);
        }
        catch
        {
            Debug.Log("There is no client to send the message: " + message);
        }
    }

    // Sends an image to the client
    public void SendImage(byte[] imageData)
    {
        try
        {
            if (!isServerRunning || remoteEndPoint == null)
            {
                Debug.LogError("Server is not running or no client is connected");
                return;
            }

            byte[] fullPacket = CreateImagePacket(imageData);
            udpServer.Send(fullPacket, fullPacket.Length, remoteEndPoint);
            Debug.Log($"Image sent to client: {remoteEndPoint.Address}:{remoteEndPoint.Port}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to send image to client: {e.Message}");
        }
    }

    // Creates a packet with image data and a header
    private byte[] CreateImagePacket(byte[] imageData)
    {
        byte[] header = BitConverter.GetBytes(-1);
        byte[] fullPacket = new byte[header.Length + imageData.Length];
        header.CopyTo(fullPacket, 0);
        imageData.CopyTo(fullPacket, header.Length);
        return fullPacket;
    }

    // Updates the UI with the received message and image
    private void Update()
    {
        receivedMessage.text = messageClient;

        if (hasNewImage && pendingImageData != null)
        {
            UpdateImageDisplay();
        }
    }

    // Updates the RawImage component with the received image
    private void UpdateImageDisplay()
    {
        try
        {
            Texture2D texture = new Texture2D(2, 2);
            if (texture.LoadImage(pendingImageData))
            {
                if (imageDisplay != null)
                {
                    imageDisplay.texture = texture;
                    Debug.Log("Server: Image displayed successfully");
                }
                else
                {
                    Debug.LogError("Server: ImageDisplay reference is null");
                }
            }
            else
            {
                Debug.LogError("Server: Failed to load image data");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Server: Error loading image: {e.Message}");
        }

        hasNewImage = false;
        pendingImageData = null;
    }
}
