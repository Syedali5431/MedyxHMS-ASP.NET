using MedyxHMS.Extensions;
using MedyxHMS.Services.Integration;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

public class VideoRoomTests
{
    [Fact]
    public void Messages_reach_the_other_side_only_and_end_with_the_room()
    {
        const int id = 900001;
        VideoRooms.Send(id, VideoRooms.Patient, "a");
        Assert.Empty(VideoRooms.Read(id, VideoRooms.Patient, 0).Messages);
        Assert.Equal(new[] { "a" }, VideoRooms.Read(id, VideoRooms.Clinician, 0).Messages);
        // A page that has just opened does not get old messages.
        Assert.Empty(VideoRooms.Read(id, VideoRooms.Clinician, -1).Messages);
        Assert.True(VideoRooms.IsHere(id, VideoRooms.Clinician));
        VideoRooms.Left(id, VideoRooms.Clinician);
        Assert.False(VideoRooms.IsHere(id, VideoRooms.Clinician));
        VideoRooms.Close(id);
        Assert.Empty(VideoRooms.Read(id, VideoRooms.Clinician, 0).Messages);
        VideoRooms.Close(id);
    }

    [Fact]
    public void A_room_keeps_few_messages()
    {
        const int id = 900002;
        for (var i = 0; i < 500; i++) VideoRooms.Send(id, VideoRooms.Patient, "x");
        Assert.InRange(VideoRooms.Read(id, VideoRooms.Clinician, 0).Messages.Count, 1, 40);
        VideoRooms.Close(id);
    }

    [Theory]
    [InlineData("/LiveConsultation/Room/5", true)]
    [InlineData("/PatientPortal/VideoVisits/Room/5", true)]
    [InlineData("/LiveConsultation", false)]
    [InlineData("/LiveConsultation/Roommate", false)]
    [InlineData("/Site/Index", false)]
    public void Only_the_rooms_may_ask_for_the_camera(string path, bool allowed) => Assert.Equal(allowed, SecurityHeadersExtensions.IsVideoRoom(path));
}
