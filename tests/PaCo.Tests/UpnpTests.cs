using System.Net;
using PaCo.Server.Services;

namespace PaCo.Tests;

public class UpnpTests
{
    [Theory]
    [InlineData("93.184.216.34", true)]
    [InlineData("192.168.178.1", false)]
    [InlineData("10.1.2.3", false)]
    [InlineData("172.20.0.1", false)]
    [InlineData("100.64.0.1", false)]   // CGNAT (DS-Lite / carrier NAT): no forwarding possible
    [InlineData("100.128.0.1", true)]
    [InlineData("0.0.0.0", false)]
    public void RecognisesConnectionsWithoutOwnPublicAddress(string ip, bool isPublic) =>
        Assert.Equal(isPublic, Upnp.IsPublic(IPAddress.Parse(ip)));
}
