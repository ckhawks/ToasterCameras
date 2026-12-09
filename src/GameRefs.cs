// GameRefs.cs
//
// b1572 removed every MonoBehaviourSingleton/NetworkBehaviourSingleton .Instance
// accessor (UIManager.Instance.Chat, ChatManager.Instance, ...). These are cached
// scene lookups for the few components we still need a handle on. Unity's
// overloaded == makes a destroyed component compare null, so a scene reload just
// triggers a fresh lookup on the next access.

using UnityEngine;

namespace ToasterCameras;

public static class GameRefs
{
    private static UIChat uiChat;
    private static ChatManager chatManager;

    public static UIChat UIChat
    {
        get
        {
            if (uiChat == null) uiChat = Object.FindAnyObjectByType<UIChat>();
            return uiChat;
        }
    }

    public static ChatManager ChatManager
    {
        get
        {
            if (chatManager == null) chatManager = Object.FindAnyObjectByType<ChatManager>();
            return chatManager;
        }
    }
}
