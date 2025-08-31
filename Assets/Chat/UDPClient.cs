using System;
using System.Net;
using System.Net.Sockets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UDPClient : MonoBehaviour
{
    private UdpClient udpClient;
    private IPEndPoint remoteEndPoint;
    public TMP_Text receivedMessage;
    public RawImage imageDisplay;
    private string messageServer;
    public bool isServerConnect = false;
    private byte[] pendingImageData;
    private bool hasNewImage = false;

    // Starts the UDP client and connects to the server
    public void StartUDPClient(string ipAddress, int port)
    {
        udpClient = new UdpClient();
        remoteEndPoint = new IPEndPoint(IPAddress.Parse(ipAddress), port);
        udpClient.BeginReceive(ReceiveData, null);
        SendData("Hello server!");
        isServerConnect = true;
    }

    // Receives data from the server
    private void ReceiveData(IAsyncResult result)
    {
        byte[] receiveBytes = udpClient.EndReceive(result, ref remoteEndPoint);

        // Check if it's an image or text message
        if (IsImageData(receiveBytes))
        {
            byte[] imageData = ExtractImageData(receiveBytes);
            DisplayImage(imageData);
        }
        else
        {
            string receiveMessage = System.Text.Encoding.UTF8.GetString(receiveBytes);
            Debug.Log("Received from server: " + receiveMessage);
            messageServer = receiveMessage;
        }

        udpClient.BeginReceive(ReceiveData, null);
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
        Debug.Log($"Client received image data of size: {imageData.Length} bytes");
    }

    // Sends a text message to the server
    public void SendData(string message)
    {
        try
        {
            byte[] sendBytes = System.Text.Encoding.UTF8.GetBytes(message);
            udpClient.Send(sendBytes, sendBytes.Length, remoteEndPoint);
            Debug.Log("Sent to server: " + message);
        }
        catch
        {
            Debug.Log("There is no server to send the message: " + message);
        }
    }

    // Sends an image to the server
    public void SendImage(byte[] imageData)
    {
        try
        {
            if (!isServerConnect || udpClient == null || remoteEndPoint == null)
            {
                Debug.LogError("Client is not connected to server");
                return;
            }

            byte[] fullPacket = CreateImagePacket(imageData);
            udpClient.Send(fullPacket, fullPacket.Length, remoteEndPoint);
            Debug.Log($"Image sent to server: {remoteEndPoint.Address}:{remoteEndPoint.Port}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to send image to server: {e.Message}");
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
        receivedMessage.text = messageServer;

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
                    Debug.Log("Client: Image displayed successfully");
                }
                else
                {
                    Debug.LogError("Client: ImageDisplay reference is null");
                }
            }
            else
            {
                Debug.LogError("Client: Failed to load image data");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Client: Error loading image: {e.Message}");
        }

        hasNewImage = false;
        pendingImageData = null;
    }
}
