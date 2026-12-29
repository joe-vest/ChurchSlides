using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace ChurchSlides.Remote;

/// <summary>Who may use the phone remote (REM-003, REM-004, REM-012; C8.1 decision 10).</summary>
public static class RemoteAccess
{
    /// <summary>A new access token: 128 random bits, base64url (REM-003).</summary>
    public static string NewToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(16));

    /// <summary>Compares in constant time, so the token can't be guessed a character at a time.</summary>
    public static bool TokenMatches(string? given, string token) =>
        given is not null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(token));

    /// <summary>
    /// A program's <c>Authorization</c> header holds the App password (REM-012, C11.4 decision 4): HTTP Basic with an empty
    /// user name, so any characters work.
    /// </summary>
    public static bool PasswordMatches(string? header, string password)
    {
        if (!AuthenticationHeaderValue.TryParse(header, out var given) || !"Basic".Equals(given.Scheme, StringComparison.OrdinalIgnoreCase))
            return false;
        try
        {
            return TokenMatches(Encoding.UTF8.GetString(Convert.FromBase64String(given.Parameter ?? "")), ":" + password);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>
    /// A local-network address (REM-004): 10/8, 172.16/12, 192.168/16, 169.254/16, loopback, IPv6 link-local or fc00::/7,
    /// also as IPv4-mapped IPv6.
    /// </summary>
    public static bool IsPrivate(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        if (IPAddress.IsLoopback(address))
            return true;
        var b = address.GetAddressBytes();
        return address.AddressFamily == AddressFamily.InterNetwork
            ? b[0] == 10 || (b[0] == 172 && (b[1] & 0xF0) == 16) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254)
            : address.IsIPv6LinkLocal || (b[0] & 0xFE) == 0xFC;
    }

    /// <summary>
    /// This PC's private IPv4 address on a network that has a default gateway, for the QR code (C8.1 decision 9).
    /// Null when there is none.
    /// </summary>
    public static IPAddress? LocalAddress()
    {
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                continue;
            var ip = nic.GetIPProperties();
            if (!ip.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)))
                continue;
            var address = ip.UnicastAddresses.Select(u => u.Address)
                .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a) && IsPrivate(a));
            if (address is not null)
                return address;
        }

        return null;
    }
}
