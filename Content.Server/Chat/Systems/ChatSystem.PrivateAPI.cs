using System.Linq;
using Content.Server._WL.Languages; // WL-Changes
using Content.Shared.Chat;
using Content.Shared.Database;
using Content.Shared.IdentityManagement;
using Content.Shared.Radio;
using Content.Shared._WL.Languages;
using Content.Shared._WL.Languages.Components;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Server.Chat.Systems;

public sealed partial class ChatSystem
{
    private void SendEntitySpeak(
        EntityUid source,
        string originalMessage,
        ChatTransmitRange range,
        string? nameOverride,
        bool hideLog = false,
        bool ignoreActionBlocker = false,
        InGameICChatType chatType = InGameICChatType.Speak,// Wl-Changes Chat Type
        string? inlineEmote = null // WL-Changes
        )
    {
        if (!_actionBlocker.CanSpeak(source) && !ignoreActionBlocker)
            return;

        var message = TransformSpeech(source, originalMessage);

        if (message.Length == 0)
        {
            // WL-Changes-End
            if (inlineEmote != null)
                SendEntityEmote(source, inlineEmote, range, nameOverride, hideLog: hideLog, ignoreActionBlocker: ignoreActionBlocker, chatType: InGameICChatType.Emote);
            // WL-Changes-Start

            return;
        }

        var speech = GetSpeechVerb(source, message);

        // get the entity's apparent name (if no override provided).
        string name;
        if (nameOverride != null)
        {
            name = nameOverride;
        }
        else
        {
            var nameEv = new TransformSpeakerNameEvent(source, Name(source));
            RaiseLocalEvent(source, nameEv);
            name = nameEv.VoiceName;
            // Check for a speech verb override
            if (nameEv.SpeechVerb != null && ProtoMan.Resolve(nameEv.SpeechVerb, out var proto))
                speech = proto;
        }

        var messageName = ChatNameLinks ? $"[textlink=\"{FormattedMessage.EscapeStringParameter(name)}\" entity=\"{GetNetEntity(source)}\" entitynamecolor=\"true\"]" : FormattedMessage.EscapeText(name);

        // WL-Change: Lang X Chat Start
        if (!_languages.TryProcessLanguageMessage(source, message, out var newMessage, out var langId))
            return;

        if (langId is not {} language)
            return;

        message = newMessage;

        var languageContext = new LanguageMessageContext(language, message);
        var pressureCheckEv = new PressureLanguageCheckEvent(language, message);
        RaiseLocalEvent(source, ref pressureCheckEv);

        if (pressureCheckEv.Cancelled)
            return;
        else if (pressureCheckEv.ForceWhisper)
        {
            SendEntityWhisper(source, originalMessage, range, null, nameOverride, chatType: InGameICChatType.Whisper, inlineEmote: inlineEmote); // Wl-Changes
            return;
        }

        message = pressureCheckEv.Message;

        var wrappedMessage = _languages.GetWrappedMessage(message, language, messageName, speech, inlineEmote: inlineEmote); // WL-Changes

        if (wrappedMessage.Length == 0)
            return;

        var obfuscatedMessage = _languages.ObfuscateMessageForLevel(message, language, LanguageLevel.Full);

        if (!ProtoMan.TryIndex(language, out var langProto))
            return;

        var obfuscationChannel = langProto.Emoting ? ChatChannel.Emotes
            : ChatChannel.Local;

        SendInVoiceRangeObfuscated(ChatChannel.Local, message, wrappedMessage, obfuscationChannel, source, range, language, messageName, languageContext, pressureCheckEv.Passability, chatType: chatType, inlineEmote: inlineEmote); // Wl-Changes
        // WL-Change: Lang X Chat End

        var ev = new EntitySpokeEvent(source, message, AppendInlineEmote(originalMessage, inlineEmote), null, null, /*WL-Changes: Languages*/obfuscatedMessage, null, language/*WL-Changes: Languages*/); // WL-Changes
        ev.LanguageContext = languageContext; // WL-Changes
        RaiseLocalEvent(source, ev, true);

        // To avoid logging any messages sent by entities that are not players, like vendors, cloning, etc.
        // Also doesn't log if hideLog is true.
        if (!HasComp<ActorComponent>(source) || hideLog)
            return;

        var originalWithInline = AppendInlineEmote(originalMessage, inlineEmote); // WL-Changes

        if (originalWithInline == message) // WL-Changes
        {
            if (name != Name(source))
                _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Say from {source} as {name}: {originalWithInline}. Obfuscated: to {obfuscatedMessage}."); //WL-Changes: Languages, Emotes
            else
                _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Say from {source}: {originalWithInline}. Obfuscated: to {obfuscatedMessage}."); //WL-Changes: Languages, Emotes
        }
        else
        {
            if (name != Name(source))
                _adminLogger.Add(LogType.Chat, LogImpact.Low,
                    $"Say from {source} as {name}, original: {originalWithInline}, transformed: {message}. Obfuscated: to {obfuscatedMessage}."); //WL-Changes: Languages, Emotes
            else
                _adminLogger.Add(LogType.Chat, LogImpact.Low,
                    $"Say from {source}, original: {originalWithInline}, transformed: {message}. Obfuscated to: {obfuscatedMessage}."); //WL-Changes: Languages, Emotes

        }
    }

    private void SendEntityWhisper(
        EntityUid source,
        string originalMessage,
        ChatTransmitRange range,
        RadioChannelPrototype? channel,
        string? nameOverride,
        bool hideLog = false,
        bool ignoreActionBlocker = false,
        InGameICChatType chatType = InGameICChatType.Whisper, // Wl-Changes Chat Type
        string? inlineEmote = null // WL-Changes
        )
    {
        if (!_actionBlocker.CanSpeak(source) && !ignoreActionBlocker)
            return;

        var message = TransformSpeech(source, FormattedMessage.RemoveMarkupOrThrow(originalMessage));

        if (message.Length == 0)
        {
            // WL-Changes-Start
            if (inlineEmote != null)
                SendEntityEmote(source, inlineEmote, range, nameOverride, hideLog: hideLog, ignoreActionBlocker: ignoreActionBlocker, chatType: InGameICChatType.Emote);
            // WL-Changes-End

            return;
        }

        // get the entity's name by visual identity (if no override provided).
        string nameIdentity = FormattedMessage.EscapeText(nameOverride ?? Identity.Name(source, EntityManager));
        // get the entity's name by voice (if no override provided).
        string name;
        if (nameOverride != null)
        {
            name = nameOverride;
        }
        else
        {
            var nameEv = new TransformSpeakerNameEvent(source, Name(source));
            RaiseLocalEvent(source, nameEv);
            name = nameEv.VoiceName;
        }
        name = ChatNameLinks ? $"[textlink=\"{FormattedMessage.EscapeStringParameter(name)}\" entity=\"{GetNetEntity(source)}\" entitynamecolor=\"true\"]" : FormattedMessage.EscapeText(name);

        //WL-Changes: Languages start
        if (!_languages.TryProcessLanguageMessage(source, message, out var newMessage, out var language))
            return;

        if (language is not {} langId ||
                !ProtoMan.TryIndex(langId, out var langProto))
            return;

        var languageContext = new LanguageMessageContext(langId, newMessage);
        var pressureCheckEv = new PressureLanguageCheckEvent(langId, newMessage) { IgnorePressure = true };
        RaiseLocalEvent(source, ref pressureCheckEv);

        if (pressureCheckEv.Cancelled)
            return;

        message = pressureCheckEv.Message;
        var obfuscatedMessage = ObfuscateMessageReadability(message, 0.2f);

        var wrappedMessage = _languages.GetWhisperWrappedMessage(message, langId, nameIdentity, inlineEmote: inlineEmote); // WL-Changes
        if (wrappedMessage.Length == 0)
            return;

        var selfLangMessage = _languages.ObfuscateMessageForLevel(message, langId, LanguageLevel.Full);
        var selfFullObfuscatedMessage = ObfuscateMessageReadability(selfLangMessage, 0.2f);
        //WL-Changes: Languages end

        var speechMessages = new Dictionary<EntityUid, string>(); // WL-Changes
        foreach (var (session, data) in GetRecipients(source, inlineEmote == null ? WhisperMuffledRange : VoiceRange, chatType)) // Wl-Changes Chat Type
        {
            EntityUid listener;

            if (session.AttachedEntity is not { Valid: true } playerEntity)
                continue;
            listener = session.AttachedEntity.Value;

            //WL-Changes: Languages start
            var afterMessage = _languages.GetUnderstoodMessage(languageContext, listener);
            if (pressureCheckEv.Passability < 1f)
                afterMessage = _languages.ObfuscateMessageReadability(afterMessage, pressureCheckEv.Passability);

            var afterObfusMessage = ObfuscateMessageReadability(afterMessage, 0.2f);
            var afterWrappedMessage = _languages.GetWhisperWrappedMessage(afterMessage, langId, nameIdentity, inlineEmote: inlineEmote); // WL-Changes
            var afterWrappedObfuscatedMessage = _languages.GetWhisperWrappedMessage(afterObfusMessage, langId, nameIdentity, false, inlineEmote); // WL-Changes
            var afterUnknownMessage = Loc.GetString("chat-manager-entity-whisper-unknown-wrap-message",
                ("message", FormattedMessage.EscapeText(afterObfusMessage)));
            if (!_languages.CanUnderstand(langId, listener))
            {
                var listenerLangMessage = afterMessage;

                if (string.IsNullOrWhiteSpace(listenerLangMessage) && inlineEmote == null) // WL-Changes
                    continue;

                var listenerFullObfuscatedMessage = afterObfusMessage;

                afterMessage = listenerLangMessage;
                afterObfusMessage = listenerFullObfuscatedMessage;

                if (langProto.Emoting && inlineEmote == null) // WL-Changes
                {
                    afterWrappedMessage = _languages.GetEmoteWrappedMessage(listenerLangMessage, source, nameIdentity);
                    if (MessageRangeCheck(session, data, range) != MessageRangeCheckResult.Full)
                        continue;

                    speechMessages[listener] = afterMessage;
                    _chatManager.ChatMessageToOne(ChatChannel.Emotes, afterMessage, afterWrappedMessage, source, false, session.Channel);
                    continue;
                }

                var listenerColor = _languages.GetColor(langProto, false);

                afterWrappedMessage = Loc.GetString("chat-manager-entity-whisper-wrap-message-lang", ("entityName", name), ("message", FormattedMessage.EscapeText(listenerLangMessage)), ("langColor", listenerColor));
                afterWrappedObfuscatedMessage = Loc.GetString("chat-manager-entity-whisper-wrap-message", ("entityName", nameIdentity), ("message", FormattedMessage.EscapeText(listenerFullObfuscatedMessage)));
                afterUnknownMessage = Loc.GetString("chat-manager-entity-whisper-unknown-wrap-message", ("message", FormattedMessage.EscapeText(listenerFullObfuscatedMessage)));
                // WL-Changes-Start
                if (inlineEmote != null)
                {
                    afterWrappedMessage = _languages.GetWhisperWrappedMessage(listenerLangMessage, langId, nameIdentity, false, inlineEmote);
                    afterWrappedObfuscatedMessage = _languages.GetWhisperWrappedMessage(listenerFullObfuscatedMessage, langId, nameIdentity, false, inlineEmote);
                    var unknownMessage = $"{FormattedMessage.EscapeText(listenerFullObfuscatedMessage)} [italic]{FormattedMessage.EscapeText(inlineEmote)}[/italic]";
                    afterUnknownMessage = Loc.GetString("chat-manager-entity-whisper-unknown-wrap-message", ("message", unknownMessage));
                }
                // WL-Changes-End
            }
            //WL-Changes: Languages end


            if (MessageRangeCheck(session, data, range) != MessageRangeCheckResult.Full)
                continue; // Won't get logged to chat, and ghosts are too far away to see the pop-up, so we just won't send it to them.

            // WL-Changes-start
            speechMessages[listener] = data.Range <= WhisperClearRange || data.Observer
                ? afterMessage
                : afterObfusMessage;
            var messageWithEmote = AppendInlineEmote(afterMessage, inlineEmote);
            var obfuscatedMessageWithEmote = AppendInlineEmote(afterObfusMessage, inlineEmote);
            // WL-Changes-end

            if (data.Range <= WhisperClearRange || data.Observer)
                _chatManager.ChatMessageToOne(ChatChannel.Whisper, /*WL-Changes: Languages*/messageWithEmote, afterWrappedMessage/*WL-Changes: Languages*/, source, false, session.Channel);
            //If listener is too far, they only hear fragments of the message
            else if (_examineSystem.InRangeUnOccluded(source, listener, WhisperMuffledRange))
                _chatManager.ChatMessageToOne(ChatChannel.Whisper, /*WL-Changes: Languages*/obfuscatedMessageWithEmote, afterWrappedObfuscatedMessage/*WL-Changes: Languages*/, source, false, session.Channel);
            //If listener is too far and has no line of sight, they can't identify the whisperer's identity
            else
                _chatManager.ChatMessageToOne(ChatChannel.Whisper, /*WL-Changes: Languages*/obfuscatedMessageWithEmote, inlineEmote == null ? afterUnknownMessage : afterWrappedObfuscatedMessage/*WL-Changes: Languages*/, source, false, session.Channel);
        }

        RaiseLocalEvent(source, new LanguageSpeechEvent(langId, speechMessages, whisper: true)); // WL-Changes
        _replay.RecordServerMessage(new ChatMessage(ChatChannel.Whisper, AppendInlineEmote(message, inlineEmote), wrappedMessage, GetNetEntity(source), null, MessageRangeHideChatForReplay(range))); // WL-Changes

        var ev = new EntitySpokeEvent(source, message, AppendInlineEmote(originalMessage, inlineEmote), channel, obfuscatedMessage, selfFullObfuscatedMessage, selfLangMessage, langId, inlineEmote); // WL-Changes
        ev.LanguageContext = languageContext; // WL-Changes
        RaiseLocalEvent(source, ev, true);

        var originalWithInline = AppendInlineEmote(originalMessage, inlineEmote); // WL-Changes

        if (!hideLog)
            if (originalWithInline == message) // WL-Changes
            {
                if (name != Name(source))
                    _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Whisper from {source} as {name}: {originalWithInline}."); // WL-Changes
                else
                    _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Whisper from {source}: {originalWithInline}."); // WL-Changes
            }
            else
            {
                if (name != Name(source))
                    _adminLogger.Add(LogType.Chat, LogImpact.Low,
                    $"Whisper from {source} as {name}, original: {originalWithInline}, transformed: {message}."); // WL-Changes
                else
                    _adminLogger.Add(LogType.Chat, LogImpact.Low,
                    $"Whisper from {source}, original: {originalWithInline}, transformed: {message}."); // WL-Changes
            }
    }

    protected override void SendEntityEmote(
        EntityUid source,
        string action,
        ChatTransmitRange range,
        string? nameOverride,
        bool hideLog = false,
        bool checkEmote = true,
        bool ignoreActionBlocker = false,
        NetUserId? author = null,
        InGameICChatType chatType = InGameICChatType.Emote // Wl-Changes Chat Type
        )
    {
        if (!_actionBlocker.CanEmote(source) && !ignoreActionBlocker)
            return;

        // get the entity's apparent name (if no override provided).
        var ent = Identity.Entity(source, EntityManager);
        string name = FormattedMessage.EscapeText(nameOverride ?? Name(ent));

        // Emotes use Identity.Name, since it doesn't actually involve your voice at all.
        var wrappedMessage = Loc.GetString("chat-manager-entity-me-wrap-message",
            ("entityName", name),
            ("entity", ent),
            ("message", FormattedMessage.RemoveMarkupOrThrow(action)));

        if (checkEmote &&
            !TryEmoteChatInput(source, action))
            return;

        SendInVoiceRange(ChatChannel.Emotes, action, wrappedMessage, source, range, author, chatType); // Wl-Changes Chat Type
        if (!hideLog)
            if (name != Name(source))
                _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Emote from {source} as {name}: {action}");
            else
                _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Emote from {source}: {action}");
    }

    // ReSharper disable once InconsistentNaming
    private void SendLOOC(EntityUid source, ICommonSession player, string message, bool hideChat)
    {
        var name = FormattedMessage.EscapeText(Identity.Name(source, EntityManager));
        name = ChatNameLinks ? $"[textlink=\"{FormattedMessage.EscapeStringParameter(name)}\" entity=\"{GetNetEntity(source)}\" color=\"{ChatChannel.LOOC.TextColor().ToHex()}\"]": FormattedMessage.EscapeText(name);
        if (_adminManager.IsAdmin(player))
        {
            if (!_adminLoocEnabled) return;
        }
        else if (!_loocEnabled) return;

        // If crit player LOOC is disabled, don't send the message at all.
        if (!_critLoocEnabled && _mobStateSystem.IsCritical(source))
            return;

        var wrappedMessage = Loc.GetString("chat-manager-entity-looc-wrap-message",
            ("entityName", name),
            ("message", FormattedMessage.EscapeText(message)));

        SendInVoiceRange(ChatChannel.LOOC, message, wrappedMessage, source, hideChat ? ChatTransmitRange.HideChat : ChatTransmitRange.Normal, player.UserId);
        _adminLogger.Add(LogType.Chat, LogImpact.Low, $"LOOC from {source}: {message}");
    }

    private void SendDeadChat(EntityUid source, ICommonSession player, string message, bool hideChat)
    {
        if (!_adminManager.IsAdmin(player) && !_deadChatEnabled)
            return;

        var clients = GetDeadChatClients();
        string wrappedMessage;
        if (_adminManager.IsAdmin(player))
        {
            var userName = ChatNameLinks ? $"[textlink=\"{FormattedMessage.EscapeStringParameter(player.Channel.UserName)}\" entity=\"{GetNetEntity(source)}\" color=\"{ChatChannel.Dead.TextColor().ToHex()}\"]" : FormattedMessage.EscapeText(player.Channel.UserName);
            wrappedMessage = Loc.GetString("chat-manager-send-admin-dead-chat-wrap-message",
                ("adminChannelName", Loc.GetString("chat-manager-admin-channel-name")),
                ("userName", (userName)),
                ("message", FormattedMessage.EscapeText(message)));
            _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Admin dead chat from {source}: {message}");
        }
        else
        {
            var playerName = ChatNameLinks ? $"[textlink=\"{FormattedMessage.EscapeStringParameter(Name(source))}\" entity=\"{GetNetEntity(source)}\" color=\"{ChatChannel.Dead.TextColor().ToHex()}\"]" : FormattedMessage.EscapeText(Name(source));
            wrappedMessage = Loc.GetString("chat-manager-send-dead-chat-wrap-message",
                ("deadChannelName", Loc.GetString("chat-manager-dead-channel-name")),
                ("playerName", (playerName)),
                ("message", FormattedMessage.EscapeText(message)));
            _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Dead chat from {source}: {message}");
        }

        _chatManager.ChatMessageToMany(ChatChannel.Dead, message, wrappedMessage, source, hideChat, true, clients.ToList(), author: player.UserId);
    }
}
