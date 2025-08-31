using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using UnityEditor;

public class TCPServer : MonoBehaviour
{
    private TcpListener tcpListener;
    private TcpClient connectedClient;
    private NetworkStream networkStream;
    private byte[] receiveBuffer;

    public bool isServerRunning;
    public TextMeshProUGUI receivedMessageText;
    [SerializeField] private RawImage imageDisplay;
    private Texture2D currentImage;

    void Awake()
    {
        UnityMainThreadDispatcher.Instance();
    }

    // Start the server
    public void StartServer(int port)
    {
        tcpListener = new TcpListener(IPAddress.Any, port);
        tcpListener.Start();
        Debug.Log("Server started, waiting for connections...");
        tcpListener.BeginAcceptTcpClient(HandleIncomingConnection, null);
        isServerRunning = true;
    }

    // Handle incoming client connections
    private void HandleIncomingConnection(IAsyncResult result)
    {
        connectedClient = tcpListener.EndAcceptTcpClient(result);
        networkStream = connectedClient.GetStream();
        Debug.Log("Client connected: " + connectedClient);
        receiveBuffer = new byte[connectedClient.ReceiveBufferSize];
        networkStream.BeginRead(receiveBuffer, 0, receiveBuffer.Length, ReceiveData, null);
        tcpListener.BeginAcceptTcpClient(HandleIncomingConnection, null);
    }

    // Send data (text or image) to the client
    public void SendData(string message)
    {
        try
        {
            if (currentImage != null) // If there is an image to send
            {
                networkStream.WriteByte(1);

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
                int totalLength = 1 + 4 + messageBytes.Length;
                byte[] fullMessage = new byte[totalLength];

                fullMessage[0] = 0;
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

    // Receive data from the client
    private async void ReceiveData(IAsyncResult result)
    {
        try
        {
            int bytesRead = networkStream.EndRead(result);
            if (bytesRead <= 0) return;

            byte messageType = receiveBuffer[0];
            Debug.Log($"Message type received: {messageType}");

            if (messageType == 0) // Text
            {
                try
                {
                    byte[] messageSizeBytes = new byte[4];
                    Buffer.BlockCopy(receiveBuffer, 1, messageSizeBytes, 0, 4);
                    int messageSize = BitConverter.ToInt32(messageSizeBytes, 0);
                    Debug.Log($"Message size: {messageSize}");

                    if (messageSize > 0 && messageSize < 1024 * 1024)
                    {
                        byte[] messageBytes = new byte[messageSize];
                        Buffer.BlockCopy(receiveBuffer, 5, messageBytes, 0, Math.Min(bytesRead - 5, messageSize));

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
                byte[] imageSizeBytes = new byte[4];
                await networkStream.ReadAsync(imageSizeBytes, 0, 4);
                int imageSize = BitConverter.ToInt32(imageSizeBytes, 0);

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