using UnityEngine;
using System.Net;
using System.Net.Sockets;
using UnityEngine.UI;
using System;
using TMPro;

public class ServerUI : MonoBehaviour
{
    public int serverPort = 5555;
    [SerializeField] private TCPServer networkServer;
    [SerializeField] private TMP_InputField messageInput;

    // Send a message from the server
    public void SendServerMessage()
    {
        if (!networkServer.isServerRunning)
        {
            Debug.Log("The server is not running");
            return;
        }

        string message = messageInput.text;
        networkServer.SendData(message);
        messageInput.text = ""; // Clear input field after sending
    }

    // Start the server
    public void StartServer()
    {
        networkServer.StartServer(serverPort);
    }

    // Open file explorer to select an image
    public void SelectImage()
    {
        if (!networkServer.isServerRunning)
        {
            Debug.Log("The server is not running");
            return;
        }
        networkServer.OpenFileExplorer();
    }

    void Start()
    {

    }

    void Update()
    {

    }
}