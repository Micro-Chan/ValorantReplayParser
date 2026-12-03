using Replay.Encoding.Archives;
using Replay.Encoding.Net;
using Replay.Models.Descriptors;
using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Unreal.Parsing;
using Replay.Valorant.Descriptors;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.Movement;

namespace Replay.Valorant.Events.Tests.Movement;

public sealed class ValorantPlayerMovementEventEnricherTests
{
    // Native remote-character RPC with two moves (move numbers 42 and 84) for character 1234.
    private const string TwoMovePayload = "BAQQBCoICBgASRMAACDEIhgBAABIhcAAAAAgACAAIBUAAAD0BwAABAgAAA4IAAAAAAAAAABEYAAAABAAEAAQFQAAABIEAAATBAAAFAQAAAAAAAAAAAgRGCUFHAAAAAA=";

    [TestCase(0.5, 0.0, 0.0, ValorantMovementKeys.Forward)]
    [TestCase(0.0, 0.5, 0.0, ValorantMovementKeys.Right)] // yaw grows clockwise: +Y is to the right of +X
    [TestCase(0.0, -0.5, 0.0, ValorantMovementKeys.Left)]
    [TestCase(-0.5, 0.0, 0.0, ValorantMovementKeys.Back)]
    [TestCase(0.35, 0.35, 0.0, ValorantMovementKeys.Forward | ValorantMovementKeys.Right)]
    [TestCase(0.0, 0.5, 90.0, ValorantMovementKeys.Forward)]
    [TestCase(0.5, 0.0, 90.0, ValorantMovementKeys.Left)]
    [TestCase(0.0, -0.5, 315.0, ValorantMovementKeys.Forward | ValorantMovementKeys.Left)]
    [TestCase(-0.5, 0.0, 315.0, ValorantMovementKeys.Back | ValorantMovementKeys.Left)]
    [TestCase(0.0, 0.0, 45.0, ValorantMovementKeys.None)]
    public void Keys_ComeFromTheInputDirectionRelativeToTheView(double x, double y, double yaw, ValorantMovementKeys keys) =>
        Assert.That(ValorantPlayerMovementEventEnricher.Keys(x, y, yaw), Is.EqualTo(keys));

    [Test]
    public void Create_ReadsViewWalkAndCrouch()
    {
        var player = new ValorantActorRef(1234, "Sarge_PC", "Brimstone", true, 1234, 900, "puuid");
        var move = new MovementMove(1, 1, new FVector(1, 2, 3), new FVector(0, 0, 0), new FVector(0, 0, 0), null, 7,
            0, 0, 0x12, 0, true, 128, 128, true, 0, 0, 0, 90, 355, null, null, true, false);

        var movement = ValorantPlayerMovementEventEnricher.Create(10f, 3, player, move);

        Assert.Multiple(() =>
        {
            Assert.That(movement.ViewYaw, Is.EqualTo(90));
            Assert.That(movement.ViewPitch, Is.EqualTo(-5), "355° is 5° down");
            Assert.That(movement.IsWalking, Is.True);
            Assert.That(movement.IsCrouching, Is.True);
            Assert.That(movement.CrouchAmount, Is.EqualTo(128 / 255.0));
            Assert.That(movement.Keys, Is.EqualTo(ValorantMovementKeys.None));
            Assert.That(movement.MoveNumber, Is.EqualTo(7u));
        });
    }

    [Test]
    public void EveryMoveIsEmittedOnce_PlacedByItsMoveNumber()
    {
        var sink = new CapturingSink();
        var enricher = new ValorantPlayerMovementEventEnricher(sink, new NetGuidCache());
        enricher.Emit(Rpc(12.5f, DecodeTwoMoves()));
        enricher.Emit(Rpc(13f, DecodeTwoMoves())); // the same moves again

        var moves = sink.Events.OfType<ValorantPlayerMovement>().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(moves.Select(m => m.MoveNumber), Is.EqualTo(new uint[] { 42, 84 }));
            Assert.That(moves[1].TimeSeconds, Is.EqualTo(12.5f));
            Assert.That(moves[0].TimeSeconds, Is.EqualTo(12.5f - 42 / 128f).Within(1e-4));
            Assert.That(moves[0].Player.ActorNetGuid, Is.EqualTo(1234u));
        });
    }

    private static RemoteCharacterUpdateBatch DecodeTwoMoves()
    {
        using var archive = new BitArchiveReader(Convert.FromBase64String(TwoMovePayload), 754);
        var decoder = (IRpcDecoder)ValorantDescriptors.CreateCatalog().ClassNetCacheDescriptors
            .Single(d => d.Path == "/Game/Characters/_Core/BaseReplayController.BaseReplayController_C_ClassNetCache")
            .FunctionFields.Single(f => f.Name == "ReplaysClientReceiveRemoteCharacterUpdatesSingleArrayNoAutonomous").Decoder!;
        var context = new FieldDecodeContext();
        return (RemoteCharacterUpdateBatch)decoder.Decode(ref context, archive).Payload!;
    }

    private static RpcReceived Rpc(float time, object payload) => new(
        time, 99, 100, 101, 7, "native class", "native function", "native export", 0,
        ExportCategory.All, 0, 0, true, payload, 1, []);

    private sealed class CapturingSink : IReplayEventSink
    {
        public List<ReplayEvent> Events { get; } = [];
        public void Emit(ReplayEvent replayEvent) => Events.Add(replayEvent);
    }
}
