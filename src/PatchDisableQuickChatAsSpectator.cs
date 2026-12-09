using HarmonyLib;

namespace ToasterCameras;

public static class PatchDisableQuickChatAsSpectator
{
    // True when the "disable quick chats while spectating" option is on and the
    // local player is currently a spectator (not on Blue/Red). Shared by every
    // quick-chat block point below and by ClientChat's send-message patch.
    public static bool ShouldSuppressLocalQuickChat()
    {
        if (Plugin.modSettings == null || !Plugin.modSettings.disableQuickChatsInSpectator) return false;

        var local = PlayerRegistry.LocalPlayer;
        if (local == null) return false;

        return local.Team != PlayerTeam.Blue && local.Team != PlayerTeam.Red;
    }

    // The number-key flow goes through ChatManager.Client_QuickChatAction, which
    // calls Client_SendChatMessageRpc directly, bypassing Client_SendChatMessage.
    // Block at Client_QuickChatAction so both the category-open (first press) and
    // the quick-chat-pick (second press) are suppressed for spectators. Private
    // since b1572, hence the string target.
    [HarmonyPatch(typeof(ChatManager), "Client_QuickChatAction")]
    private class PatchChatManagerClientQuickChatAction
    {
        [HarmonyPrefix]
        private static bool Prefix(int index)
        {
            if (ShouldSuppressLocalQuickChat())
            {
                Plugin.Log($"Ignoring quick chat action ({index}) because local player is in spectator");
                return false;
            }

            return true;
        }
    }

    // Belt-and-suspenders: other mods (e.g. ToasterQuickChatPlus) may open the
    // quick-chat category UI directly, bypassing Client_QuickChatAction. b1572
    // removed SetQuickChatEnabled; the private OpenQuickChat(QuickChatCategory) is
    // the single open path now, so block it while the local player is a spectator.
    [HarmonyPatch(typeof(ChatManager), "OpenQuickChat")]
    private class PatchChatManagerOpenQuickChat
    {
        [HarmonyPrefix]
        private static bool Prefix()
        {
            if (ShouldSuppressLocalQuickChat())
            {
                Plugin.Log("Ignoring OpenQuickChat because local player is in spectator");
                return false;
            }

            return true;
        }
    }
}
