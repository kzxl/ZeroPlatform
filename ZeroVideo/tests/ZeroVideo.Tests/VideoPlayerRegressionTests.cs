using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using ZeroVideo.Core;
using ZeroVideo.Playback;

namespace ZeroVideo.Tests
{
    public class VideoPlayerRegressionTests
    {
        [Fact]
        public void EnqueueFrame_DropOldest_ReturnsTrueAndKeepsNewestFramesInFifoOrder()
        {
            var player = new VideoPlayer { MaxQueueCapacity = 2, DropStrategy = FrameDropStrategy.DropOldest };
            long? droppedIndex = null;
            player.FrameDropped += (_, frame) => droppedIndex = frame.FrameIndex;
            var first = NewFrame(1);
            var second = NewFrame(2);
            var third = NewFrame(3);

            Assert.True(player.EnqueueFrame(first));
            Assert.True(player.EnqueueFrame(second));
            Assert.True(player.EnqueueFrame(third));

            Assert.Equal(1, droppedIndex);
            Assert.True(first.IsDisposed);
            Assert.Equal(1, player.DroppedFramesCount);
            Assert.Equal(2, player.QueueCount);
            Assert.True(player.StepNextFrame());
            Assert.Same(second, player.CurrentFrame);
            Assert.True(player.StepNextFrame());
            Assert.Same(third, player.CurrentFrame);
        }

        [Fact]
        public void EnqueueFrame_DropNewest_ReturnsFalseAndKeepsExistingFrames()
        {
            var player = new VideoPlayer { MaxQueueCapacity = 2, DropStrategy = FrameDropStrategy.DropNewest };
            long? droppedIndex = null;
            player.FrameDropped += (_, frame) => droppedIndex = frame.FrameIndex;
            var first = NewFrame(1);
            var second = NewFrame(2);
            var rejected = NewFrame(3);

            Assert.True(player.EnqueueFrame(first));
            Assert.True(player.EnqueueFrame(second));
            Assert.False(player.EnqueueFrame(rejected));

            Assert.Equal(3, droppedIndex);
            Assert.True(rejected.IsDisposed);
            Assert.Equal(1, player.DroppedFramesCount);
            Assert.Equal(2, player.QueueCount);
            Assert.True(player.StepNextFrame());
            Assert.Same(first, player.CurrentFrame);
            Assert.True(player.StepNextFrame());
            Assert.Same(second, player.CurrentFrame);
        }

        [Fact]
        public async Task VideoPlayer_ConcurrentOperations_CompleteWithoutExceptions()
        {
            var player = new VideoPlayer { MaxQueueCapacity = 8 };
            var errors = new ConcurrentQueue<Exception>();
            var workers = Enumerable.Range(0, 6).Select(worker => Task.Run(() =>
            {
                try
                {
                    for (int i = 0; i < 500; i++)
                    {
                        switch (worker)
                        {
                            case 0:
                            case 1:
                                player.EnqueueFrame(NewFrame(worker * 500 + i));
                                break;
                            case 2:
                                player.Update();
                                player.StepNextFrame();
                                break;
                            case 3:
                                player.Play();
                                player.Pause();
                                break;
                            case 4:
                                player.Stop();
                                break;
                            default:
                                player.MaxQueueCapacity = 8;
                                player.DropStrategy = (i & 1) == 0 ? FrameDropStrategy.DropOldest : FrameDropStrategy.DropNewest;
                                _ = player.State;
                                _ = player.CurrentFrame;
                                _ = player.DroppedFramesCount;
                                break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    errors.Enqueue(ex);
                }
            })).ToArray();

            await Task.WhenAll(workers);
            player.Stop();

            Assert.Empty(errors);
            Assert.InRange(player.QueueCount, 0, player.MaxQueueCapacity);
            Assert.Equal(PlaybackState.Stopped, player.State);
        }

        private static VideoFrameBuffer NewFrame(long index) =>
            VideoFramePool.Shared.Rent(2, 2, VideoPixelFormat.Gray8, 0, index);
    }
}
