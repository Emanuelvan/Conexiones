using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.IO;

public class UDPServerUI : MonoBehaviour
{
    public int serverPort = 5556;
    [SerializeField] private UDPServer server;
    [SerializeField] private TMP_InputField messageInput;

    // Sends a message from the server to the client
    public void SendClientMessage()
    {
        if (!server.isServerRunning)
        {
            Debug.Log("The server is not running");
            return;
        }

        if (string.IsNullOrEmpty(messageInput.text))
        {
            Debug.Log("The Chat entry is empty");
            return;
        }

        string message = messageInput.text;
        server.SendData(message);
        messageInput.text = "";
    }

    // Starts the UDP server
    public void StartServer()
    {
        server.StartUdpServer(serverPort);
    }

    // Opens the file explorer to select an image and sends it to the client
    public void OpenFileExplorer()
    {
        var path = UnityEditor.EditorUtility.OpenFilePanel("Select Image", "", "png,jpg,jpeg");
        if (!string.IsNullOrEmpty(path))
        {
            byte[] imageData = File.ReadAllBytes(path);
            server.SendImage(imageData);
        }
    }
}
