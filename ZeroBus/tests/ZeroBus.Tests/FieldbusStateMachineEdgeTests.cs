using System;
using Xunit;
using ZeroBus.Can;
using ZeroBus.CanOpen;
using ZeroBus.EtherCat;

namespace ZeroBus.Tests
{
    public class FieldbusStateMachineEdgeTests
    {
        [Fact]
        public void CanFrame_StandardAndExtendedIdsRespectTheirWireWidths()
        {
            var standard = CanFrame.CreateStandard(0x7FF, new byte[8]);
            var extended = CanFrame.CreateExtended(0x1FFFFFFF, new byte[8]);

            Assert.Equal(0x7FFu, standard.Id);
            Assert.False(standard.IsExtended);
            Assert.Equal(0x1FFFFFFFu, extended.Id);
            Assert.True(extended.IsExtended);
            Assert.Equal(0x7FFu, CanFrame.CreateStandard(0xFFFF, Array.Empty<byte>()).Id);
            Assert.Equal(0x1FFFFFFFu, CanFrame.CreateExtended(0xFFFFFFFF, Array.Empty<byte>()).Id);
        }

        [Fact]
        public void CanFrame_ClampsOversizedPayloadDlcToCanFdLimit()
        {
            var frame = CanFrame.CreateExtended(0x123, new byte[65]);
            Assert.Equal(64, frame.Dlc);
        }

        [Fact]
        public void CiA402_StatuswordTransitionsAndFaultResetDecodeCorrectly()
        {
            var driveStates = new[]
            {
                (0x0040, CiA402State.SwitchOnDisabled),
                (0x0021, CiA402State.ReadyToSwitchOn),
                (0x0023, CiA402State.SwitchedOn),
                (0x0027, CiA402State.OperationEnabled),
                (0x0008, CiA402State.Fault),
                (0x0040, CiA402State.SwitchOnDisabled)
            };

            foreach (var (statusword, expected) in driveStates)
                Assert.Equal(expected, CiA402Drive.DecodeStatusword((ushort)statusword));
        }

        [Fact]
        public async System.Threading.Tasks.Task EtherCat_TransitionsAndRejectsTruncatedDatagrams()
        {
            using var transport = new VirtualEtherCatTransport();
            await transport.ConnectAsync();
            var master = new EtherCatMaster(transport);

            foreach (var state in new[] { EtherCatState.PreOp, EtherCatState.SafeOp, EtherCatState.Op })
            {
                await master.TransitionStateAsync(state);
                Assert.Equal(state, master.MasterState);
                Assert.Equal(state, await master.ReadAlStateAsync());
            }

            Assert.Throws<ArgumentException>(() => EtherCatDatagram.Deserialize(new byte[11], out _));
            var truncatedPayload = new byte[12];
            truncatedPayload[6] = 1;
            Assert.Throws<ArgumentException>(() => EtherCatDatagram.Deserialize(truncatedPayload, out _));
        }
    }
}
