using System;
using System.Linq;
using Xunit;

namespace San3ty.Application.UnitTests;

public class CreditCardValidationTests
{
    private static bool ValidateCreditCard(string cardNumber, string cardExpiry, string cardCvc, out string? error)
    {
        error = null;
        var cardNum = (cardNumber ?? "").Replace(" ", "").Trim();
        var exp = (cardExpiry ?? "").Trim();
        var cvc = (cardCvc ?? "").Trim();

        if (string.IsNullOrWhiteSpace(cardNum) || string.IsNullOrWhiteSpace(exp) || string.IsNullOrWhiteSpace(cvc))
        {
            error = "يرجى استكمال وإدخال بيانات البطاقة البنكية كاملة.";
            return false;
        }

        if (cardNum.Length < 15 || cardNum.Length > 19 || !cardNum.All(char.IsDigit))
        {
            error = "رقم البطاقة البنكية غير صالح.";
            return false;
        }

        var expParts = exp.Split('/');
        if (expParts.Length != 2 || !int.TryParse(expParts[0], out var month) || !int.TryParse(expParts[1], out var yearSuffix))
        {
            error = "صيغة تاريخ انتهاء البطاقة غير صحيحة.";
            return false;
        }

        if (month < 1 || month > 12)
        {
            error = "شهر انتهاء البطاقة غير صحيح.";
            return false;
        }

        var fullYear = 2000 + yearSuffix;
        var now = DateTime.UtcNow;
        if (fullYear < now.Year || (fullYear == now.Year && month < now.Month))
        {
            error = "البطاقة البنكية منتهية الصلاحية.";
            return false;
        }

        if (cvc.Length < 3 || cvc.Length > 4 || !cvc.All(char.IsDigit))
        {
            error = "رمز الأمان (CVC) غير صحيح.";
            return false;
        }

        return true;
    }

    [Theory]
    [InlineData("", "12/28", "123", false)]
    [InlineData("4242", "12/28", "123", false)]
    [InlineData("4242424242424242", "", "123", false)]
    [InlineData("4242424242424242", "13/28", "123", false)]
    [InlineData("4242424242424242", "01/20", "123", false)] // Expired
    [InlineData("4242424242424242", "12/28", "", false)]
    [InlineData("4242424242424242", "12/28", "12", false)] // CVC too short
    [InlineData("4242424242424242", "12/28", "abc", false)] // CVC letters
    [InlineData("4242 4242 4242 4242", "12/28", "123", true)] // Valid spaced
    [InlineData("4242424242424242", "12/28", "123", true)] // Valid unspaced
    [InlineData("4000000000000002", "11/29", "888", true)] // Valid future
    public void Test_CreditCardValidation_Scenarios(string number, string expiry, string cvc, bool expectedValid)
    {
        var isValid = ValidateCreditCard(number, expiry, cvc, out var error);
        Assert.Equal(expectedValid, isValid);
        if (!expectedValid)
        {
            Assert.NotNull(error);
        }
    }
}
