using UnityEngine;
using System.Net;
using System;
using System.Net.Sockets;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using UnityEditor;

public class TCPClient : MonoBehaviour
{
    private TcpClient tcpClient;
    private NetworkStream networkStream;
    private byte[] receiveBuffer;

    public bool inServerConnect;
    public TextMeshProUGUI receivedMessageText;
    [SerializeField] private RawImage imageDisplay;
    private Texture2D currentImage;

    void Awake()
    {
        UnityMainThreadDispatcher.Instance();
    }

    // Connect to the server
    public void ConnectToServer(string ipAddress, int port)
    {
        tcpClient = new TcpClient();
        tcpClient.Connect(IPAddress.Parse(ipAddress), port);
        networkStream = tcpClient.GetStream();
        receiveBuffer = new byte[tcpClient.ReceiveBufferSize];
        networkStream.BeginRead(receiveBuffer, 0, receiveBuffer.Length, ReceiveData, null);
        inServerConnect = true;
        Debug.Log("Connected to server");
    }

    // Send data (text or image) to the server
    public void SendData(string message)
    {
        try
        {
            if (currentImage != null) // If there is an image to send
            {
                // Send flag for image
                networkStream.WriteByte(1);

                // Send image
                byte[] imageBytes = currentImage.EncodeToPNG();
                byte[] imageSizeBytes = BitConverter.GetBytes(imageBytes.Length);
                networkStream.Write(imageSizeBytes, 0, 4);
                networkStream.Write(imageBytes, 0, imageBytes.Length);
                currentImage = null;
                Debug.Log($"Sent image of size: {imageBytes.Length}");
            }
            else if (!string.IsNullOrEmpty(message)) // If there is text to send
            {
                byte[] messageBytes = System.Text.Encoding.UTF8.GetBytes(message);
                int totalLength = 1 + 4 + messageBytes.Length; // type + size + message
                byte[] fullMessage = new byte[totalLength];

                fullMessage[0] = 0; // text type
                Buffer.BlockCopy(BitConverter.GetBytes(messageBytes.Length), 0, fullMessage, 1, 4);
                Buffer.BlockCopy(messageBytes, 0, fullMessage, 5, messageBytes.Length);

                networkStream.Write(fullMessage, 0, fullMessage.Length);
                networkStream.Flush();

                Debug.Log($"Sent message: {message} (size: {messageBytes.Length})");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error sending data: {e.Message}");
        }
    }

    // Receive data from the server
    private async void ReceiveData(IAsyncResult result)
    {
        try
        {
            int bytesRead = networkStream.EndRead(result);
            if (bytesRead <= 0) return;

            // Read message type from the received buffer
            byte messageType = receiveBuffer[0];
            Debug.Log($"Message type received: {messageType}");

            if (messageType == 0) // Text
            {
                try
                {
                    // Read the next 4 bytes from the buffer we already have
                    byte[] messageSizeBytes = new byte[4];
                    Buffer.BlockCopy(receiveBuffer, 1, messageSizeBytes, 0, 4);
                    int messageSize = BitConverter.ToInt32(messageSizeBytes, 0);
                    Debug.Log($"Message size: {messageSize}");

                    if (messageSize > 0 && messageSize < 1024 * 1024) // Limit of 1MB for messages
                    {
                        // Read the message using the rest of the buffer
                        byte[] messageBytes = new byte[messageSize];
                        Buffer.BlockCopy(receiveBuffer, 5, messageBytes, 0, Math.Min(bytesRead - 5, messageSize));

                        // If we need more data, read it
                        int remainingBytes = messageSize - (bytesRead - 5);
                        if (remainingBytes > 0)
                        {
                            int offset = bytesRead - 5;
                            while (offset < messageSize)
                            {
                                int read = await networkStream.ReadAsync(messageBytes, offset, messageSize - offset);
                                if (read == 0) break;
                                offset += read;
                            }
                        }

                        string message = System.Text.Encoding.UTF8.GetString(messageBytes);
                        Debug.Log($"Message received: {message}");

                        UnityMainThreadDispatcher.Instance().Enqueue(() =>
                        {
                            if (receivedMessageText != null)
                            {
                                receivedMessageText.text += message + "\n";
                                Debug.Log($"Updated UI with message: {message}");
                            }
                            else
                            {
                                Debug.LogError("receivedMessageText is null");
                            }
                        });
                    }
                    else
                    {
                        Debug.LogError($"Invalid message size: {messageSize}");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"Error processing text message: {e.Message}");
                }
            }
            else if (messageType == 1) // Image
            {
                // Read image size
                byte[] imageSizeBytes = new byte[4];
                await networkStream.ReadAsync(imageSizeBytes, 0, 4);
                int imageSize = BitConverter.ToInt32(imageSizeBytes, 0);

                // Read image
                byte[] imageBytes = new byte[imageSize];
                int bytesReceived = 0;
                while (bytesReceived < imageSize)
                {
                    int chunk = await networkStream.ReadAsync(imageBytes, bytesReceived, imageSize - bytesReceived);
                    if (chunk == 0) break;
                    bytesReceived += chunk;
                }

                UnityMainThreadDispatcher.Instance().Enqueue(() =>
                {
                    Texture2D tex = new Texture2D(2, 2);
                    if (tex.LoadImage(imageBytes))
                    {
                        imageDisplay.texture = tex;
                        Debug.Log("Image received and displayed");
                    }
                });
            }

            // Continue listening
            networkStream.BeginRead(receiveBuffer, 0, receiveBuffer.Length, ReceiveData, null);
        }
        catch (Exception e)
        {
            Debug.LogError($"Error in ReceiveData: {e.Message}\n{e.StackTrace}");
        }
    }

    // Open file explorer to select an image
    public void OpenFileExplorer()
    {
        string path = EditorUtility.OpenFilePanel("Select Image", "", "png,jpg,jpeg");
        if (path.Length != 0)
        {
            StartCoroutine(LoadImage(path));
        }
    }

    // Load the selected image
    private IEnumerator LoadImage(string path)
    {
        UnityWebRequest www = UnityWebRequestTexture.GetTexture("file://" + path);
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            currentImage = DownloadHandlerTexture.GetContent(www);
        }
        else
        {
            Debug.LogError("Error loading image: " + www.error);
        }
    }
}