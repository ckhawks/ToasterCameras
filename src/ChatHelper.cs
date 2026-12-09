namespace ToasterCameras;

// Helper for posting client-side system messages into chat. Since b1572 the chat
// log lives on ChatManager (UIChat just renders ChatRegistry), and system lines
// are built with ChatMessage.CreateSystem. Local only, not networked.
public static class ChatHelper
{
    public static void AddSystemMessage(string content)
    {
        var chatManager = GameRefs.ChatManager;
        if (chatManager == null) return;

        chatManager.AddChatMessage(ChatMessage.CreateSystem(content));
    }
}
