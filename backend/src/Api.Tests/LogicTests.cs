using Api.Data;
using Api.Features;
using Api.Security;
using System.Security.Cryptography;
using Xunit;

namespace Api.Tests;

public class LogicTests
{
    [Theory]
    [InlineData("chua-thu", null, 0)]
    [InlineData("chua-thu", 0L, 0)]
    [InlineData("da-coc", 200000L, 200000)]
    [InlineData("da-thu-du", null, 500000)]
    [InlineData("da-thu-du", 500000L, 500000)]
    public void Payment(string status, long? amount, long expected)
    {
        Assert.Null(Orders.ValidatePayment(500000, 120000, 0, status, amount, out var paid));
        var order = new Order { Price = 500000, ToolCost = 120000, PaidAmount = paid, Status = "xong" };
        Assert.Equal(380000, order.Profit);
        Assert.Equal(500000 - expected, order.Due);
    }

    [Theory]
    [InlineData("da-coc", 0)]
    [InlineData("da-coc", 500000)]
    [InlineData("da-coc", 500001)]
    [InlineData("da-coc", -1)]
    [InlineData("chua-thu", 1)]
    [InlineData("da-thu-du", 200000)]
    [InlineData("unknown", 0)]
    public void RejectInconsistentAmounts(string status, long amount) =>
        Assert.NotNull(Orders.ValidatePayment(500000, 0, 0, status, amount, out _));

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(10, -1, 0)]
    [InlineData(10, 0, -1)]
    public void RejectNegativeCosts(long price, long tool, long other) =>
        Assert.NotNull(Orders.ValidatePayment(price, tool, other, "chua-thu", 0, out _));

    [Fact]
    public void EncryptsWithFreshNonceAndAuthenticatesRecord()
    {
        var cipher = new CredentialCipher(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        var id = Guid.NewGuid();
        var secret = Guid.NewGuid().ToString();
        var value = cipher.Encrypt(id, secret);
        Assert.False(value.SequenceEqual(cipher.Encrypt(id, secret)));
        Assert.True(cipher.Decrypt(id, value) == secret);
        Assert.Throws<AuthenticationTagMismatchException>(() => cipher.Decrypt(Guid.NewGuid(), value));
        value[^1] ^= 1;
        Assert.Throws<AuthenticationTagMismatchException>(() => cipher.Decrypt(id, value));
    }

    [Fact]
    public void Requires256BitKey() =>
        Assert.Throws<InvalidOperationException>(() => new CredentialCipher(Convert.ToBase64String(new byte[16])));
}
