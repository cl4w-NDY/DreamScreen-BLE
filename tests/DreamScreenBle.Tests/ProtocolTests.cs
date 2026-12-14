using DreamScreenBle;
using Xunit;

public class ProtocolTests
{
    [Fact]
    public void Encodes_commands_like_the_ble_command_set()
    {
        Assert.Equal("#Bw1", Protocol.SetMode(Mode.Video));
        Assert.Equal("#Bw0", Protocol.SetMode(Mode.Idle));
        Assert.Equal("#Cw005", Protocol.SetBrightness(5));
        Assert.Equal("#Cw100", Protocol.SetBrightness(140));
        Assert.Equal("#Ew255007000", Protocol.SetColor(new Rgb(255, 7, 0)));
        Assert.Equal("#Mw6", Protocol.SetShow(6));
        Assert.Equal("#Dwynyy", Protocol.SetZones(new Zones(Top: true, Bottom: false, Left: true, Right: true)));
    }

    [Fact]
    public void Parses_responses_and_button_presses()
    {
        var updates = Protocol.Parse("#Br3 #Cu060\0#Er000128255#Mr4\r\n#Drnyyn").ToList();

        Assert.Equal(
            new Update[]
            {
                new ModeUpdate(3),
                new BrightnessUpdate(60),
                new ColorUpdate(new Rgb(0, 128, 255)),
                new ShowUpdate(4),
                new ZoneUpdate(new Zones(Top: false, Bottom: true, Left: true, Right: false)),
            },
            updates);
    }

    [Fact]
    public void Ignores_garbage_and_echoed_writes()
    {
        Assert.Empty(Protocol.Parse("#Bw1 hello #E #Crxx"));
    }
}
