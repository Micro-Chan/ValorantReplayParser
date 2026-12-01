using Replay.Encoding.Archives;
using Replay.Models.Descriptors;
using Replay.Models.Net;
using Replay.Unreal.Parsing;
using Replay.Valorant.AbilitySystem;

namespace Replay.Valorant.Descriptors;

public sealed class AresAbilitySystemComponentDescriptor : ExportGroupDescriptor<AresAbilitySystemComponentDescriptor>,
    IRepLayoutCustomDeltaPayload
{
    public override string Path => ActiveGameplayEffectsDecoder.ComponentPath;
    public override ExportCategory Categories => ExportCategory.Ability;
    public override ExportGroupKind Kind => ExportGroupKind.Component;

    public NetObjectReference Owner { get; set; }
    public NetObjectReference Instigator { get; set; }
    public uint AresAttributeSet { get; set; }

    /// <summary>
    /// Buff/debuff FastArray delta carried after the property stream, typically the full effect list when the
    /// component is first replicated. Either an <see cref="ActiveGameplayEffectsDelta"/> or, when the body does not
    /// match the expected shape, a <see cref="ValorantRawPayload"/>.
    /// </summary>
    public object? ActiveGameplayEffects { get; set; }

    protected override void Configure()
    {
        AddProperty(x => x.Owner).ObjectNetGuid();
        AddProperty(x => x.Instigator).ObjectNetGuid();
        AddProperty(x => x.AresAttributeSet);
    }

    public void ReadCustomDelta(ref FieldDecodeContext context, FBitArchive payload)
    {
        // Native custom-delta entries framed like class-net-cache entries: handle, bit count, body. The handle is
        // serialized against the class-net-cache's declared length (37 on 13.10), and ActiveGameplayEffects is
        // identified by name, so neither is hard-coded.
        NetFieldExportGroup? cache = null;
        if (context.NetGuidCache is not { } guidCache ||
            !guidCache.ExportGroupsByPath.TryGetValue(ActiveGameplayEffectsDecoder.ComponentPath + "_ClassNetCache", out cache))
        {
            ActiveGameplayEffects = ActiveGameplayEffectsDecoder.KeepRaw(
                ref context, payload, "class-net-cache export group is unknown");
            MarkDecoded(nameof(ActiveGameplayEffects));
            return;
        }

        var maxHandle = (int)Math.Max(cache.NetFieldExportsLength, 2);
        using var checkpoint = payload.CreateCheckpoint();
        try
        {
            object? effects = null;
            while (!payload.AtEnd)
            {
                var handle = payload.ReadSerializedInt(maxHandle);
                var bits = payload.ReadIntPacked();
                if (bits > payload.BitsRemaining)
                {
                    throw new ArchiveReadException(ArchiveErrorCode.InvalidCount,
                        nameof(AresAbilitySystemComponentDescriptor), payload.Position, payload.Length, 0,
                        $"Native delta handle {handle} declares {bits} bits with {payload.BitsRemaining} remaining.");
                }

                using var body = payload.ReadSubArchive(checked((int)bits));
                if (handle < cache.NetFieldExportsLength &&
                    cache.NetFieldExports[handle]?.Name == ActiveGameplayEffectsDecoder.FieldName)
                {
                    effects = ActiveGameplayEffectsDecoder.DecodeOrRaw(ref context, body);
                }
                else
                {
                    body.SkipRemaining();
                }
            }

            checkpoint.Commit();
            if (effects is not null)
            {
                ActiveGameplayEffects = effects;
                MarkDecoded(nameof(ActiveGameplayEffects));
            }
        }
        catch (ArchiveReadException exception)
        {
            checkpoint.Dispose();
            ActiveGameplayEffects = ActiveGameplayEffectsDecoder.KeepRaw(ref context, payload, exception.Message);
            MarkDecoded(nameof(ActiveGameplayEffects));
        }
    }
}
