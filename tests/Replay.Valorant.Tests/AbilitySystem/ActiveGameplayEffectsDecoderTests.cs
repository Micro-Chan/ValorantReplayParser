using Replay.Encoding.Archives;
using Replay.Encoding.Net;
using Replay.Models.Net;
using Replay.Unreal.Parsing;
using Replay.Valorant.AbilitySystem;
using Replay.Valorant.Descriptors;

namespace Replay.Valorant.Tests.AbilitySystem;

public sealed class ActiveGameplayEffectsDecoderTests
{
    private const uint StimNetGuid = 812;
    private const string StimPath =
        "/Game/Characters/Sarge/S0/Ability_E/Buff_Sarge_E_SpeedStim.Default__Buff_Sarge_E_SpeedStim_C";

    // 13.10 component handles; the decoder binds them by name, so these only need to match the fake export table.
    private const uint DefHandle = 26;
    private const uint ModifiedAttributesHandle = 27;
    private const uint DurationHandle = 33;
    private const uint PeriodHandle = 34;
    private const uint StackCountHandle = 41;
    private const uint LevelHandle = 46;
    private const uint StartServerWorldTimeHandle = 51;
    private const uint EffectContextHandle = 45;

    [Test]
    public void Decode_ReadsEffectFieldsAndSkipsUnmodelledProperties()
    {
        var archive = CreateArchive(writer => WriteDelta(writer, arrayKey: 7, baseKey: 6, removed: [], changed: [
            element => WriteStimElement(element, id: 3),
        ]));
        var context = CreateContext();

        var result = new ActiveGameplayEffectsDecoder().Decode(ref context, archive);
        var delta = (ActiveGameplayEffectsDelta)result.Payload!;
        var effect = delta.Updates.Single();

        Assert.Multiple(() =>
        {
            Assert.That(archive.AtEnd, Is.True);
            Assert.That(delta.ArrayReplicationKey, Is.EqualTo(7));
            Assert.That(delta.BaseReplicationKey, Is.EqualTo(6));
            Assert.That(delta.RemovedIds, Is.Empty);
            Assert.That(effect.ReplicationId, Is.EqualTo(3));
            Assert.That(effect.Definition, Is.EqualTo(new NetObjectReference(StimNetGuid, StimPath)));
            Assert.That(effect.EffectName, Is.EqualTo("Buff_Sarge_E_SpeedStim"));
            Assert.That(effect.Duration, Is.EqualTo(4f));
            Assert.That(effect.Period, Is.Zero);
            Assert.That(effect.StackCount, Is.EqualTo(1));
            Assert.That(effect.Level, Is.EqualTo(1f));
            Assert.That(effect.StartServerWorldTime, Is.EqualTo(61.5f));
        });
    }

    [Test]
    public void Decode_ReadsRemovedIdsAndPartialElements()
    {
        var archive = CreateArchive(writer => WriteDelta(writer, arrayKey: 9, baseKey: 8, removed: [3, 4], changed: [
            element =>
            {
                element.WriteInt32(5);
                WriteField(element, StackCountHandle, payload => payload.WriteInt32(2));
                element.WriteIntPacked(0);
            },
        ]));
        var context = CreateContext();

        var delta = ActiveGameplayEffectsDecoder.ReadDelta(ref context, archive);
        var effect = delta.Updates.Single();

        Assert.Multiple(() =>
        {
            Assert.That(delta.RemovedIds, Is.EqualTo(new[] { 3, 4 }));
            Assert.That(effect.ReplicationId, Is.EqualTo(5));
            Assert.That(effect.StackCount, Is.EqualTo(2));
            Assert.That(effect.Definition, Is.Null);
            Assert.That(effect.EffectName, Is.Null);
            Assert.That(effect.Duration, Is.Null);
        });
    }

    [Test]
    public void Decode_KeepsUnexpectedLayoutAsRawPayload()
    {
        // Duration sent as 16 bits instead of a 32-bit float: a layout change must not fail the whole read.
        var archive = CreateArchive(writer => WriteDelta(writer, arrayKey: 1, baseKey: 0, removed: [], changed: [
            element =>
            {
                element.WriteInt32(2);
                WriteField(element, DurationHandle, payload => payload.WriteBits([0x34, 0x12], 16));
                element.WriteIntPacked(0);
            },
        ]));
        var bitCount = archive.BitsRemaining;
        var context = CreateContext();

        var payload = new ActiveGameplayEffectsDecoder().Decode(ref context, archive).Payload;

        Assert.Multiple(() =>
        {
            Assert.That(payload, Is.TypeOf<ValorantRawPayload>());
            Assert.That(((ValorantRawPayload)payload!).BitCount, Is.EqualTo(bitCount));
            Assert.That(archive.AtEnd, Is.True);
        });
    }

    [Test]
    public void Decode_RejectsUnsupportedSerializationModeAsRawPayload()
    {
        var archive = CreateArchive(writer =>
        {
            writer.WriteBit(false);
            writer.WriteInt32(0);
        });
        var context = CreateContext();

        var payload = new ActiveGameplayEffectsDecoder().Decode(ref context, archive).Payload;

        Assert.That(payload, Is.TypeOf<ValorantRawPayload>());
    }

    [Test]
    public void ComponentCustomDelta_UsesClassNetCacheLengthForHandleWidth()
    {
        // 13.10 declares 37 class-net-cache entries, so the handle is 6 bits wide and ActiveGameplayEffects is 1.
        var archive = CreateArchive(writer =>
        {
            var body = new BitWriter();
            WriteDelta(body, arrayKey: 2, baseKey: 0, removed: [], changed: [element => WriteStimElement(element, id: 1)]);
            writer.WriteSerializedInt(1, 37);
            writer.WriteIntPacked((uint)body.BitCount);
            writer.WriteBits(body.ToArray(), body.BitCount);
        });
        var context = CreateContext();
        var component = new AresAbilitySystemComponentDescriptor();

        component.ReadCustomDelta(ref context, archive);
        var delta = (ActiveGameplayEffectsDelta)component.ActiveGameplayEffects!;

        Assert.Multiple(() =>
        {
            Assert.That(archive.AtEnd, Is.True);
            Assert.That(component.HasDecoded(nameof(component.ActiveGameplayEffects)), Is.True);
            Assert.That(delta.Updates.Single().EffectName, Is.EqualTo("Buff_Sarge_E_SpeedStim"));
        });
    }

    [Test]
    public void ComponentCustomDelta_KeepsBrokenFramingAsRawPayloadWithoutThrowing()
    {
        var archive = CreateArchive(writer =>
        {
            writer.WriteSerializedInt(1, 37);
            writer.WriteIntPacked(5000);
            writer.WriteInt32(0);
        });
        var bitCount = archive.BitsRemaining;
        var context = CreateContext();
        var component = new AresAbilitySystemComponentDescriptor();

        Assert.DoesNotThrow(() => component.ReadCustomDelta(ref context, archive));
        Assert.Multiple(() =>
        {
            Assert.That(component.ActiveGameplayEffects, Is.TypeOf<ValorantRawPayload>());
            Assert.That(((ValorantRawPayload)component.ActiveGameplayEffects!).BitCount, Is.EqualTo(bitCount));
            Assert.That(archive.AtEnd, Is.True);
        });
    }

    [Test]
    public void Catalog_MapsAbilitiesAndBuffsComponentAndRegistersFastArray()
    {
        var catalog = ValorantDescriptors.CreateCatalog();
        var cache = catalog.ClassNetCacheDescriptors.Single(d =>
            d.Path == ActiveGameplayEffectsDecoder.ComponentPath + "_ClassNetCache");

        Assert.Multiple(() =>
        {
            Assert.That(catalog.SubobjectClassPaths["AbilitiesAndBuffsComponent"],
                Is.EqualTo(ActiveGameplayEffectsDecoder.ComponentPath));
            Assert.That(cache.FunctionFields.Select(f => f.Name), Does.Contain(ActiveGameplayEffectsDecoder.FieldName));
        });
    }

    [Test]
    public void Decode_ReadsEffectContextSource()
    {
        var archive = CreateArchive(writer => WriteDelta(writer, arrayKey: 1, baseKey: 0, removed: [], changed: [
            element =>
            {
                element.WriteInt32(4);
                WriteField(element, DefHandle, payload => payload.WriteIntPacked(StimNetGuid));
                WriteField(element, EffectContextHandle, payload => WriteContext(payload, instigator: 770, causer: 29964,
                    flag: 1, sourceObject: 3088));
                element.WriteIntPacked(0);
            },
        ]));
        var context = CreateContext();

        var source = ActiveGameplayEffectsDecoder.ReadDelta(ref context, archive).Updates.Single().Source;

        Assert.Multiple(() =>
        {
            Assert.That(source, Is.Not.Null);
            Assert.That(source!.Instigator!.Value.NetGuid, Is.EqualTo(770));
            Assert.That(source.EffectCauser!.Value.NetGuid, Is.EqualTo(29964));
            Assert.That(source.ContextFlag, Is.EqualTo(1));
            Assert.That(source.SourceObject!.Value.NetGuid, Is.EqualTo(3088));
        });
    }

    [Test]
    public void Decode_ReadsContextWithOnlyInstigatorAndSourceObject()
    {
        // Heal-block on hit: instigator plus the weapon, no causer or flag.
        var archive = CreateArchive(writer => WriteDelta(writer, arrayKey: 1, baseKey: 0, removed: [], changed: [
            element =>
            {
                element.WriteInt32(4);
                WriteField(element, EffectContextHandle, payload => WriteContext(payload, instigator: 974, causer: null,
                    flag: null, sourceObject: 51554));
                element.WriteIntPacked(0);
            },
        ]));
        var context = CreateContext();

        var source = ActiveGameplayEffectsDecoder.ReadDelta(ref context, archive).Updates.Single().Source!;

        Assert.Multiple(() =>
        {
            Assert.That(source.Instigator!.Value.NetGuid, Is.EqualTo(974));
            Assert.That(source.EffectCauser, Is.Null);
            Assert.That(source.ContextFlag, Is.Null);
            Assert.That(source.SourceObject!.Value.NetGuid, Is.EqualTo(51554));
        });
    }

    [Test]
    public void Decode_DropsUnknownContextShapeButKeepsTheEffect()
    {
        var archive = CreateArchive(writer => WriteDelta(writer, arrayKey: 1, baseKey: 0, removed: [], changed: [
            element =>
            {
                element.WriteInt32(4);
                WriteField(element, DefHandle, payload => payload.WriteIntPacked(StimNetGuid));
                WriteField(element, EffectContextHandle, payload =>
                {
                    payload.WriteBit(true);
                    payload.WriteBits([1], 8);
                    payload.WriteBits([0b0000100], 7); // AbilityCDO: not observed on 13.10, so not modelled
                    payload.WriteIntPacked(5);
                    payload.WriteBit(false);
                    payload.WriteBit(false);
                });
                element.WriteIntPacked(0);
            },
        ]));
        var context = CreateContext();

        var effect = ActiveGameplayEffectsDecoder.ReadDelta(ref context, archive).Updates.Single();

        Assert.Multiple(() =>
        {
            Assert.That(archive.AtEnd, Is.True);
            Assert.That(effect.Source, Is.Null);
            Assert.That(effect.EffectName, Is.EqualTo("Buff_Sarge_E_SpeedStim"));
        });
    }

    [Test]
    public void Decode_InvalidContextHasNoSource()
    {
        var archive = CreateArchive(writer => WriteDelta(writer, arrayKey: 1, baseKey: 0, removed: [], changed: [
            element =>
            {
                element.WriteInt32(4);
                WriteField(element, EffectContextHandle, payload =>
                {
                    payload.WriteBit(false);
                    payload.WriteBits([0], 1);
                });
                element.WriteIntPacked(0);
            },
        ]));
        var context = CreateContext();

        Assert.That(ActiveGameplayEffectsDecoder.ReadDelta(ref context, archive).Updates.Single().Source, Is.Null);
    }

    private static void WriteContext(BitWriter payload, uint? instigator, uint? causer, uint? flag, uint? sourceObject)
    {
        payload.WriteBit(true);
        payload.WriteBits([1], 8);
        payload.WriteBits([(byte)((instigator is null ? 0 : 1) | (causer is null ? 0 : 2))], 7);
        if (instigator is { } i) payload.WriteIntPacked(i);
        if (causer is { } c) payload.WriteIntPacked(c);
        payload.WriteBit(flag is not null);
        payload.WriteBit(sourceObject is not null);
        if (flag is { } f) payload.WriteInt32((int)f);
        if (sourceObject is { } s) payload.WriteIntPacked(s);
    }

    [TestCase("/Game/A/Buff_X.Default__Buff_X_C", "Buff_X")]
    [TestCase("Buff_Y.Default__Buff_Y_C", "Buff_Y")]
    [TestCase("/Game/A/Debuff_Z", "Debuff_Z")]
    [TestCase("", null)]
    [TestCase(null, null)]
    public void EffectName_IsTheAssetName(string? path, string? expected) =>
        Assert.That(ActiveGameplayEffectUpdate.GetEffectName(path), Is.EqualTo(expected));

    private static FieldDecodeContext CreateContext()
    {
        var cache = new NetGuidCache();
        cache.AddExportGroup(Group(ActiveGameplayEffectsDecoder.ComponentPath, 1, 62, new Dictionary<uint, string>
        {
            [DefHandle] = "Def",
            [ModifiedAttributesHandle] = "ModifiedAttributes",
            [DurationHandle] = "Duration",
            [PeriodHandle] = "Period",
            [StackCountHandle] = "StackCount",
            [LevelHandle] = "Level",
            [StartServerWorldTimeHandle] = "StartServerWorldTime",
            [EffectContextHandle] = "EffectContext",
        }));
        cache.AddExportGroup(Group(ActiveGameplayEffectsDecoder.ComponentPath + "_ClassNetCache", 2, 37,
            new Dictionary<uint, string> { [1] = ActiveGameplayEffectsDecoder.FieldName }));
        cache.SetNetGuidPath(StimNetGuid, StimPath);
        return new FieldDecodeContext { NetGuidCache = cache };
    }

    private static NetFieldExportGroup Group(string path, uint index, int length, Dictionary<uint, string> names)
    {
        var exports = new NetFieldExport?[length];
        foreach (var (handle, name) in names)
        {
            exports[handle] = new NetFieldExport { Handle = handle, CompatibleChecksum = handle, Name = name };
        }

        return new NetFieldExportGroup { PathName = path, PathNameIndex = index, NetFieldExports = exports };
    }

    private static void WriteStimElement(BitWriter element, int id)
    {
        element.WriteInt32(id);
        WriteField(element, DefHandle, payload => payload.WriteIntPacked(StimNetGuid));
        WriteField(element, ModifiedAttributesHandle, payload => payload.WriteBits([0xAB, 0xCD], 16));
        WriteField(element, DurationHandle, payload => payload.WriteSingle(4f));
        WriteField(element, PeriodHandle, payload => payload.WriteSingle(0f));
        WriteField(element, StackCountHandle, payload => payload.WriteInt32(1));
        WriteField(element, LevelHandle, payload => payload.WriteSingle(1f));
        WriteField(element, StartServerWorldTimeHandle, payload => payload.WriteSingle(61.5f));
        element.WriteIntPacked(0);
    }

    private static void WriteDelta(BitWriter writer, int arrayKey, int baseKey, int[] removed,
        Action<BitWriter>[] changed)
    {
        writer.WriteBit(true);
        writer.WriteInt32(arrayKey);
        writer.WriteInt32(baseKey);
        writer.WriteInt32(removed.Length);
        writer.WriteInt32(changed.Length);
        foreach (var id in removed)
        {
            writer.WriteInt32(id);
        }

        foreach (var writeElement in changed)
        {
            writeElement(writer);
        }
    }

    private static BitArchiveReader CreateArchive(Action<BitWriter> write)
    {
        var writer = new BitWriter();
        write(writer);
        return new BitArchiveReader(writer.ToArray(), writer.BitCount);
    }

    private static void WriteField(BitWriter writer, uint handle, Action<BitWriter> writePayload)
    {
        var payload = new BitWriter();
        writePayload(payload);
        writer.WriteIntPacked(handle + 1);
        writer.WriteIntPacked((uint)payload.BitCount);
        writer.WriteBits(payload.ToArray(), payload.BitCount);
    }

    private sealed class BitWriter
    {
        private readonly List<bool> _bits = [];

        public int BitCount => _bits.Count;

        public void WriteBit(bool value) => _bits.Add(value);

        public void WriteBits(byte[] bytes, int bitCount)
        {
            for (var i = 0; i < bitCount; i++) WriteBit((bytes[i >> 3] & (1 << (i & 7))) != 0);
        }

        public void WriteInt32(int value) => WriteBits(BitConverter.GetBytes(value), 32);

        public void WriteSingle(float value) => WriteBits(BitConverter.GetBytes(value), 32);

        public void WriteIntPacked(uint value)
        {
            do
            {
                var next = (byte)((value & 0x7F) << 1);
                value >>= 7;
                if (value != 0) next |= 1;
                WriteBits([next], 8);
            } while (value != 0);
        }

        /// <summary>Mirrors <see cref="FBitArchive.ReadSerializedInt"/>.</summary>
        public void WriteSerializedInt(uint value, uint maxValue)
        {
            uint written = 0;
            for (uint mask = 1; written + mask < maxValue && mask != 0; mask <<= 1)
            {
                var bit = (value & mask) != 0;
                WriteBit(bit);
                if (bit) written |= mask;
            }
        }

        public byte[] ToArray()
        {
            var bytes = new byte[(_bits.Count + 7) / 8];
            for (var i = 0; i < _bits.Count; i++)
            {
                if (_bits[i]) bytes[i >> 3] |= (byte)(1 << (i & 7));
            }

            return bytes;
        }
    }
}
