using Content.Shared._WL.Languages;
using Content.Shared.Inventory;
using Content.Shared.Radio;
using Content.Shared.Speech;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Chat;

/// <summary>
/// This event should be sent everytime an entity talks (Radio, local chat, etc...).
/// The event is sent to both the entity itself, and all clothing (For stuff like voice masks).
/// </summary>
public sealed class TransformSpeakerNameEvent : EntityEventArgs, IInventoryRelayEvent
{
    public SlotFlags TargetSlots { get; } = SlotFlags.WITHOUT_POCKET;
    public EntityUid Sender;
    public string VoiceName;
    public ProtoId<SpeechVerbPrototype>? SpeechVerb;

    public TransformSpeakerNameEvent(EntityUid sender, string name)
    {
        Sender = sender;
        VoiceName = name;
        SpeechVerb = null;
    }
}

/// <summary>
/// Raised broadcast in order to transform speech.transmit
/// </summary>
public sealed class TransformSpeechEvent : CancellableEntityEventArgs, IInventoryRelayEvent
{
    public SlotFlags TargetSlots { get; } = SlotFlags.WITHOUT_POCKET;
    public EntityUid Sender;
    public string Message;

    public TransformSpeechEvent(EntityUid sender, string message)
    {
        Sender = sender;
        Message = message;
    }
}

public sealed class CheckIgnoreSpeechBlockerEvent : EntityEventArgs
{
    public EntityUid Sender;
    public bool IgnoreBlocker;

    public CheckIgnoreSpeechBlockerEvent(EntityUid sender, bool ignoreBlocker)
    {
        Sender = sender;
        IgnoreBlocker = ignoreBlocker;
    }
}

/// <summary>
/// Raised on an entity when it speaks, either through 'say' or 'whisper'.
/// </summary>
public sealed class EntitySpokeEvent : EntityEventArgs
{
    public readonly EntityUid Source;
    public readonly string Message;
    public readonly string OriginalMessage;
    public readonly string? ObfuscatedMessage; // not null if this was a whisper

    // WL-Changes-start: Speech barks
    /// <summary>
    /// Whether the message originally had a radio channel. Unlike <see cref="Channel"/>,
    /// this is not cleared after a radio transmitter handles the message.
    /// </summary>
    public readonly bool WasRadio;
    // WL-Changes-end

    //WL-Changes: Languages start
    public readonly string? LangMessage;
    public readonly string? LangObfusMessage;

    public readonly ProtoId<LanguagePrototype>? Language;
    public LanguageMessageContext? LanguageContext; // WL-Changes
    //WL-Changes: Languages end
    public readonly string? InlineEmote; // WL-Changes

    /// <summary>
    ///     If the entity was trying to speak into a radio, this was the channel they were trying to access. If a radio
    ///     message gets sent on this channel, this should be set to null to prevent duplicate messages.
    /// </summary>
    public RadioChannelPrototype? Channel;

    public EntitySpokeEvent(EntityUid source, string message, string originalMessage, RadioChannelPrototype? channel, string? obfuscatedMessage, /*WL-Changes: Languages*/string? langMessage, string? langObfusMessage, ProtoId<LanguagePrototype>? language = null/*WL-Changes: Languages*/, string? inlineEmote = null) // WL-Changes
    {
        Source = source;
        Message = message;
        OriginalMessage = originalMessage; // Corvax-TTS: Spec symbol sanitize
        Channel = channel;
        WasRadio = channel != null; // WL-Changes: Speech barks
        ObfuscatedMessage = obfuscatedMessage;
        //WL-Changes: Languages start
        LangMessage = langMessage;
        LangObfusMessage = langObfusMessage;
        Language = language;
        //WL-Changes: Languages end
        InlineEmote = inlineEmote; // WL-Changes
    }
}

/// <summary>
/// Checks if an entity link can be clicked on or not, so that it may be teleported to.
/// </summary>
/// <param name="Target">Target we are attempting to teleport to.</param>
/// <param name="Pure">If pure is true, will only act as an attempt event. If pure is false, will teleport to the entity.</param>
[ByRefEvent]
public record struct ClickEntityLinkEvent(EntityUid Target, bool Pure)
{
    public bool Handled;
}

/// <summary>
/// Net Message that is sent when a client clicks a link in the chat box.
/// </summary>
/// <param name="target">Target entity of the text link</param>
[Serializable, NetSerializable]
public sealed class ChatLinkClickedRequestEvent(NetEntity target) : EntityEventArgs
{
    public readonly NetEntity Target = target;
}
