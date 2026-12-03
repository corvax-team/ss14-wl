//WL-Changes: Languages start
using Content.Server._WL.Languages;
using Content.Shared._WL.Languages;
using Robust.Shared.Prototypes;
//WL-Changes: Languages end
using Content.Server.Administration.Logs;
using Content.Server.Chat.Systems;
using Content.Server.Power.Components;
using Content.Shared.Chat;
using Content.Shared.Database;
using Content.Shared.Radio;
using Content.Shared.Radio.Components;
using Content.Shared.Radio.EntitySystems;
using Content.Shared.Speech;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Replays;
using Robust.Shared.Utility;

namespace Content.Server.Radio.EntitySystems;

/// <inheritdoc/>
public sealed partial class RadioSystem : SharedRadioSystem
{
    [Dependency] private INetManager _netMan = default!;
    [Dependency] private IReplayRecordingManager _replay = default!;
    [Dependency] private IAdminLogManager _adminLogger = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private EntityQuery<TelecomExemptComponent> _exemptQuery = default!;

    [Dependency] private LanguagesSystem _languages = default!; //WL-Changes: Languages

    // set used to prevent radio feedback loops.
    private readonly HashSet<string> _messages = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<IntrinsicRadioReceiverComponent, RadioReceiveEvent>(OnIntrinsicReceive);
        SubscribeLocalEvent<IntrinsicRadioTransmitterComponent, EntitySpokeEvent>(OnIntrinsicSpeak);
    }

    private void OnIntrinsicSpeak(EntityUid uid, IntrinsicRadioTransmitterComponent component, EntitySpokeEvent args)
    {
        if (args.Channel != null && component.Channels.Contains(args.Channel.ID))
        {
            SendRadioMessage(uid, args.Message, args.Channel, uid, languageContext: args.LanguageContext, inlineEmote: args.InlineEmote); // WL-Changes
            args.Channel = null; // prevent duplicate messages from other listeners.
        }
    }

    private void OnIntrinsicReceive(EntityUid uid, IntrinsicRadioReceiverComponent component, ref RadioReceiveEvent args)
    {
        if (TryComp(uid, out ActorComponent? actor))
            _netMan.ServerSendMessage(args.ChatMsg, actor.PlayerSession.Channel);
    }

    // WL-Changes-Start
    private static string AppendInlineEmote(string message, string? inlineEmote)
    {
        return inlineEmote == null ? message : $"{message} {inlineEmote}";
    }
    // WL-Changes-End

    /// <inheritdoc/>
    public override void SendRadioMessage(EntityUid messageSource, string message, RadioChannelPrototype channel, EntityUid radioSource, bool escapeMarkup = true,
        LanguageMessageContext? languageContext = null, string? inlineEmote = null) // WL-Changes
    {
        // TODO if radios ever garble / modify messages, feedback-prevention needs to be handled better than this.
        var messageKey = inlineEmote == null ? message : $"{message} {inlineEmote}"; // WL-Changes

        if (!_messages.Add(messageKey)) // WL-Changes
            return;

        var evt = new TransformSpeakerNameEvent(messageSource, MetaData(messageSource).EntityName);
        RaiseLocalEvent(messageSource, evt);

        var name = evt.VoiceName;
        name = _chat.ChatNameLinks ? $"[textlink=\"{FormattedMessage.EscapeStringParameter(name)}\" entity=\"{GetNetEntity(messageSource)}\" color=\"{channel.Color.ToHex()}\"]" : FormattedMessage.EscapeText(name);

        SpeechVerbPrototype speech;
        if (evt.SpeechVerb != null && ProtoMan.Resolve(evt.SpeechVerb, out var evntProto))
            speech = evntProto;
        else
            speech = _chat.GetSpeechVerb(messageSource, message);

        var content = escapeMarkup
            ? FormattedMessage.EscapeText(message)
            : message;

        var sendAttemptEv = new RadioSendAttemptEvent(channel, radioSource);
        RaiseLocalEvent(ref sendAttemptEv);
        RaiseLocalEvent(radioSource, ref sendAttemptEv);
        var canSend = !sendAttemptEv.Cancelled;

        //WL-Changes: Languages start
        if (languageContext == null)
        {
            if (!_languages.TryProcessLanguageMessage(messageSource, message, out var newMessage, out var language) ||
                language is not {} languageId)
            {
                _messages.Remove(messageKey); // WL-Changes
                return;
            }

            languageContext = new LanguageMessageContext(languageId, newMessage);
        }

        var langId = languageContext.Language;
        content = languageContext.Message;

        var checkLanguageEv = new RadioLanguageCheckEvent(content, langId);
        RaiseLocalEvent(messageSource, ref checkLanguageEv);

        canSend = canSend && !checkLanguageEv.Cancelled;
        content = checkLanguageEv.Message;
        //WL-Changes: Languages end

        var sourceMapId = Transform(radioSource).MapID;
        var hasActiveServer = HasActiveServer(sourceMapId, channel.ID);
        var sourceServerExempt = _exemptQuery.HasComp(radioSource);

        var radioMessages = new Dictionary<EntityUid, string>(); // WL-Changes
        var radioQuery = EntityQueryEnumerator<ActiveRadioComponent, TransformComponent>();
        while (canSend && radioQuery.MoveNext(out var receiver, out var radio, out var transform))
        {
            if (!radio.ReceiveAllChannels)
            {
                if (!radio.Channels.Contains(channel.ID) || (TryComp<IntercomComponent>(receiver, out var intercom) &&
                                                             !intercom.SupportedChannels.Contains(channel.ID)))
                    continue;
            }

            if (!channel.LongRange && transform.MapID != sourceMapId && !radio.GlobalReceive)
                continue;

            var needServer = !channel.LongRange && !sourceServerExempt;
            if (needServer && !hasActiveServer)
                continue;

            var attemptEv = new RadioReceiveAttemptEvent(channel, radioSource, receiver);
            RaiseLocalEvent(ref attemptEv);
            RaiseLocalEvent(receiver, ref attemptEv);
            if (attemptEv.Cancelled)
                continue;

            //WL-Changes-start
            var listener = HasComp<IntrinsicRadioReceiverComponent>(receiver) ? receiver : transform.ParentUid;
            if (!radioMessages.TryGetValue(listener, out var listenerMessage))
            {
                listenerMessage = _languages.GetUnderstoodMessage(languageContext, listener);
                if (checkLanguageEv.Passability < 1f)
                    listenerMessage = _languages.ObfuscateMessageReadability(listenerMessage, checkLanguageEv.Passability);

                radioMessages.Add(listener, listenerMessage);
            }
            var wrappedMsg = _languages.GetRadioWrappedMessageFor(
                content,
                langId,
                listener,
                name,
                speech,
                channel,
                listenerMessage: escapeMarkup ? FormattedMessage.EscapeText(listenerMessage) : listenerMessage,
                inlineEmote: inlineEmote); // WL-Changes

            if (string.IsNullOrEmpty(wrappedMsg))
                continue;

            var chatMsg = new ChatMessage(
                ChatChannel.Radio,
                AppendInlineEmote(listenerMessage, inlineEmote), // WL-Changes
                wrappedMsg,
                NetEntity.Invalid,
                null);
            var chatMsgEv = new MsgChatMessage { Message = chatMsg };

            var ev = new RadioReceiveEvent(
                AppendInlineEmote(message, inlineEmote), // WL-Changes
                messageSource,
                channel,
                radioSource,
                chatMsgEv);

            RaiseLocalEvent(receiver, ref ev);
            // WL-Changes-end
        }

        if (name != Name(messageSource))
            _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Radio message from {ToPrettyString(messageSource):user} as {name} on {channel.LocalizedName}: {AppendInlineEmote(message, inlineEmote)}"); // WL-Changes
        else
            _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Radio message from {ToPrettyString(messageSource):user} on {channel.LocalizedName}: {AppendInlineEmote(message, inlineEmote)}"); // WL-Changes

        //WL-Changes-start
        var logChat = new ChatMessage(
            ChatChannel.Radio,
            AppendInlineEmote(message, inlineEmote), // WL-Changes
            content,
            NetEntity.Invalid,
            null
        );
        _replay.RecordServerMessage(logChat);
        // WL-Changes-end

        _messages.Remove(messageKey); // WL-Changes
    }

    // WL-Changes-start: NanoChat channel availability
    /// <summary>
    ///     Returns whether the map has a powered telecom server that supports the requested channel.
    /// </summary>
    public bool HasActiveServer(MapId mapId, ProtoId<RadioChannelPrototype> channelId)
    {
        var servers = EntityQuery<TelecomServerComponent, EncryptionKeyHolderComponent, ApcPowerReceiverComponent, TransformComponent>();
        foreach (var (_, keys, power, transform) in servers)
        {
            if (transform.MapID == mapId &&
                power.Powered &&
                keys.Channels.Contains(channelId))
            {
                return true;
            }
        }
        return false;
    }
    // WL-Changes-end
}
