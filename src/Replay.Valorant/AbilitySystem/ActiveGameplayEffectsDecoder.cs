using Replay.Encoding.Archives;
using Replay.Models.Descriptors;
using Replay.Models.Diagnostics;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Unreal.Parsing;
using Replay.Valorant.Descriptors;

namespace Replay.Valorant.AbilitySystem;

/// <summary>
/// Decodes the <c>ActiveGameplayEffects</c> FastArray of <c>AresAbilitySystemComponent</c>.
/// </summary>
/// <remarks>
/// Element properties use the component's own export handles, so they are bound by export name against the replay's
/// export table rather than by fixed handle. Every element property is length-prefixed; properties not modelled by
/// <see cref="ActiveGameplayEffectUpdate"/> are skipped. A payload that does not match the expected FastArray shape
/// is kept as a <see cref="ValorantRawPayload"/> with a <see cref="ReplayDiagnosticCode.RawPayloadFallback"/>
/// diagnostic, so a format change surfaces as a warning instead of failing the whole read.
/// </remarks>
public sealed class ActiveGameplayEffectsDecoder : IRpcDecoder
{
    public const string ComponentPath = "/Script/ShooterGame.AresAbilitySystemComponent";
    public const string FieldName = "ActiveGameplayEffects";

    private const int MaxElementCount = 4096;

    public DecodedPayloadResult Decode(ref FieldDecodeContext context, FBitArchive archive)
    {
        var value = DecodeOrRaw(ref context, archive);
        return new DecodedPayloadResult(value, 1, []);
    }

    /// <summary>Decodes a FastArray body, falling back to a raw payload on a malformed body.</summary>
    internal static object DecodeOrRaw(ref FieldDecodeContext context, FBitArchive body)
    {
        string fallbackReason;
        using (var checkpoint = body.CreateCheckpoint())
        {
            try
            {
                var delta = ReadDelta(ref context, body);
                checkpoint.Commit();
                return delta;
            }
            catch (ArchiveReadException exception)
            {
                fallbackReason = exception.Message;
            }
            catch (OverflowException exception)
            {
                fallbackReason = exception.Message;
            }
        }

        return KeepRaw(ref context, body, fallbackReason);
    }

    /// <summary>Consumes the remaining bits as a raw payload and records a fallback diagnostic.</summary>
    internal static ValorantRawPayload KeepRaw(ref FieldDecodeContext context, FBitArchive archive, string reason)
    {
        var bitCount = checked((int)archive.BitsRemaining);
        var data = archive.ReadBits(bitCount);
        context.Diagnostics?.Add(new ReplayDiagnostic(
            ReplayDiagnosticCode.RawPayloadFallback,
            $"Field '{FieldName}' fell back to raw payload: {reason}",
            context.CurrentPacketId,
            context.ChannelIndex,
            context.CurrentTimeSeconds,
            context.ExportGroupPath,
            FieldName));
        return new ValorantRawPayload("FActiveGameplayEffectsContainer", bitCount, data);
    }

    /// <summary>Reads one FastArray delta body and requires it to be fully consumed.</summary>
    public static ActiveGameplayEffectsDelta ReadDelta(ref FieldDecodeContext context, FBitArchive body)
    {
        if (!body.ReadBit())
        {
            throw Invalid(body, "Unsupported FastArray serialization mode.");
        }

        var arrayKey = body.ReadInt32();
        var baseKey = body.ReadInt32();
        var removedCount = body.ReadInt32();
        var changedCount = body.ReadInt32();
        if (removedCount is < 0 or > MaxElementCount || changedCount is < 0 or > MaxElementCount)
        {
            throw Invalid(body, $"Invalid FastArray counts: {removedCount} removed, {changedCount} changed.");
        }

        var removed = new int[removedCount];
        for (var i = 0; i < removed.Length; i++)
        {
            removed[i] = body.ReadInt32();
        }

        var exports = ResolveExports(context);
        var updates = new ActiveGameplayEffectUpdate[changedCount];
        for (var i = 0; i < updates.Length; i++)
        {
            updates[i] = ReadElement(ref context, body, exports);
        }

        body.EnsureFullyConsumed(FieldName);
        return new ActiveGameplayEffectsDelta(arrayKey, baseKey, removed, updates);
    }

    private static NetFieldExport?[] ResolveExports(FieldDecodeContext context) =>
        context.NetGuidCache?.ExportGroupsByPath.TryGetValue(ComponentPath, out var group) == true
            ? group.NetFieldExports
            : [];

    private static ActiveGameplayEffectUpdate ReadElement(
        ref FieldDecodeContext context,
        FBitArchive body,
        NetFieldExport?[] exports)
    {
        var id = body.ReadInt32();
        NetObjectReference? definition = null;
        float? duration = null, period = null, level = null, startTime = null;
        int? stackCount = null;
        GameplayEffectSource? source = null;

        while (true)
        {
            var encodedHandle = body.ReadIntPacked();
            if (encodedHandle == 0)
            {
                break;
            }

            var handle = checked((int)(encodedHandle - 1));
            var bits = body.ReadIntPacked();
            if (bits > body.BitsRemaining)
            {
                throw Invalid(body, $"Effect property handle {handle} declares {bits} bits with {body.BitsRemaining} remaining.");
            }

            using var property = body.ReadSubArchive(checked((int)bits));
            var name = (uint)handle < (uint)exports.Length ? exports[handle]?.Name : null;
            switch (name)
            {
                case "Def":
                    definition = PrimitiveDecoders.ObjectNetGuid.Decode(ref context, property).ObjectReferenceValue;
                    property.EnsureFullyConsumed("ActiveGameplayEffect.Def");
                    break;
                case "Duration":
                    duration = ReadFloat(property, name);
                    break;
                case "Period":
                    period = ReadFloat(property, name);
                    break;
                case "Level":
                    level = ReadFloat(property, name);
                    break;
                case "StartServerWorldTime":
                    startTime = ReadFloat(property, name);
                    break;
                case "StackCount":
                    stackCount = ReadInt32(property, name);
                    break;
                case "EffectContext":
                    source = ReadEffectContextOrNull(ref context, property);
                    break;
                default:
                    property.SkipRemaining();
                    break;
            }
        }

        return new ActiveGameplayEffectUpdate
        {
            ReplicationId = id,
            Definition = definition,
            Duration = duration,
            Period = period,
            StackCount = stackCount,
            Level = level,
            StartServerWorldTime = startTime,
            Source = source,
        };
    }

    // Ares effect context, verified on every context of the 13.10 local matches:
    //   1 bit   valid
    //   8 bits  constant 1 (unidentified header)
    //   7 bits  presence flags: bit 0 Instigator, bit 1 EffectCauser (only these two observed)
    //   object  Instigator / EffectCauser, when present
    //   1 bit   has ContextFlag, 1 bit has SourceObject
    //   32 bits ContextFlag, object SourceObject, when present
    // A context outside that shape is reported and dropped; the rest of the effect still decodes.
    private const uint ContextHeader = 1;
    private const uint KnownContextFields = 0b11;

    private static GameplayEffectSource? ReadEffectContextOrNull(ref FieldDecodeContext context, FBitArchive property)
    {
        string reason;
        try
        {
            if (!property.ReadBit())
            {
                property.SkipRemaining();
                return null;
            }

            var header = (uint)property.ReadBitsToUInt64(8);
            var fields = (uint)property.ReadBitsToUInt64(7);
            if (header != ContextHeader)
            {
                reason = $"unexpected header {header}";
            }
            else if ((fields & ~KnownContextFields) != 0)
            {
                reason = $"unknown context fields 0b{Convert.ToString(fields, 2)}";
            }
            else
            {
                var instigator = (fields & 1) != 0 ? ReadObject(ref context, property) : (NetObjectReference?)null;
                var causer = (fields & 2) != 0 ? ReadObject(ref context, property) : (NetObjectReference?)null;
                var hasFlag = property.ReadBit();
                var hasSourceObject = property.ReadBit();
                uint? flag = hasFlag ? property.ReadUInt32() : null;
                var sourceObject = hasSourceObject ? ReadObject(ref context, property) : (NetObjectReference?)null;
                if (property.AtEnd)
                {
                    return new GameplayEffectSource(instigator, causer, sourceObject, flag);
                }

                reason = $"{property.BitsRemaining} bits left unread";
            }
        }
        catch (ArchiveReadException exception)
        {
            reason = exception.Message;
        }

        property.SkipRemaining();
        context.Diagnostics?.Add(new ReplayDiagnostic(
            ReplayDiagnosticCode.RawPayloadFallback,
            $"Field '{FieldName}.EffectContext' was not decoded: {reason}",
            context.CurrentPacketId,
            context.ChannelIndex,
            context.CurrentTimeSeconds,
            context.ExportGroupPath,
            "EffectContext"));
        return null;
    }

    private static NetObjectReference ReadObject(ref FieldDecodeContext context, FBitArchive archive) =>
        PrimitiveDecoders.ObjectNetGuid.Decode(ref context, archive).ObjectReferenceValue;

    private static float ReadFloat(FBitArchive property, string name)
    {
        RequireBits(property, 32, name);
        return property.ReadSingle();
    }

    private static int ReadInt32(FBitArchive property, string name)
    {
        RequireBits(property, 32, name);
        return property.ReadInt32();
    }

    private static void RequireBits(FBitArchive property, long expected, string name)
    {
        if (property.BitsRemaining != expected)
        {
            throw Invalid(property, $"Effect property '{name}' has {property.BitsRemaining} bits; expected {expected}.");
        }
    }

    private static ArchiveReadException Invalid(FBitArchive archive, string detail) =>
        new(ArchiveErrorCode.InvalidCount, nameof(ActiveGameplayEffectsDecoder),
            archive.Position, archive.Length, 0, detail);
}
