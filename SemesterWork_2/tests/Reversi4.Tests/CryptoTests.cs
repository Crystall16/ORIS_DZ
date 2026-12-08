using Reversi4.Shared;

namespace Reversi4.Tests;

[TestClass]
public class CryptoTests
{
    [TestMethod]
    public void EncryptThenDecrypt_ReturnsSameText()
    {
        string text = "{\"Type\":\"Join\",\"Nickname\":\"Осень\"}";
        Assert.AreEqual(text, Crypto.Decrypt(Crypto.Encrypt(text)));
    }

    [TestMethod]
    public void SameText_GivesDifferentCipherEachTime_AndHidesText()
    {
        string a = Crypto.Encrypt("Nickname");
        string b = Crypto.Encrypt("Nickname");
        Assert.AreNotEqual(a, b);                     // IV каждый раз новый
        Assert.IsFalse(a.Contains("Nickname"));
    }
}
