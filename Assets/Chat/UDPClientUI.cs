using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.IO;

public class UDPClientUI : MonoBehaviour
{
    public int serverPort = 5555;
    public string serverAddress = "127.0.0.1";
    [SerializeField] private UDPClient client;
    [SerializeField] private TMP_InputField messageInput;

    // Sends a message from the client to the server
    public void SendServerMessage()
    {
        if (!client.isServerConnect)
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
        client.SendData(message);
        messageInput.text = "";
    }

    // Connects the client to the server
    public void ConnectToServer()
    {
        client.StartUDPClient(serverAddress, serverPort);
    }

    // Opens the file explorer to select an image and sends it to the server
    public void OpenFileExplorer()
    {
        var path = UnityEditor.EditorUtility.OpenFilePanel("Select Image", "", "png,jpg,jpeg");
        if (!string.IsNullOrEmpty(path))
        {
            byte[] imageData = File.ReadAllBytes(path);
            client.SendImage(imageData);
        }
    }
}
