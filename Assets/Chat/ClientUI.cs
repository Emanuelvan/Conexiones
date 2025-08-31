using UnityEngine;
using TMPro;

public class ClientUI : MonoBehaviour
{
    public int serverPort = 5555;
    public string serverAddress = "127.0.0.1";
    [SerializeField] private TMP_InputField messageInput;
    [SerializeField] private TCPClient networkClient;

    // Send a message from the client
    public void SendClientMessage()
    {
        if (!networkClient.inServerConnect)
        {
            Debug.Log("The client is not connected");
            return;
        }

        string message = messageInput.text;
        networkClient.SendData(message);
        messageInput.text = ""; // Clear input field after sending
    }

    // Connect the client to the server
    public void ConnectClient()
    {
        networkClient.ConnectToServer(serverAddress, serverPort);
    }

    // Open file explorer to select an image
    public void SelectImage()
    {
        if (!networkClient.inServerConnect)
        {
            Debug.Log("The client is not connected");
            return;
        }
        networkClient.OpenFileExplorer();
    }

    void Start()
    {

    }

    void Update()
    {

    }
}