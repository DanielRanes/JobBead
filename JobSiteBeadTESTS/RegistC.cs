using JobSiteBEAD.Controllers;
using JobSiteBEAD.Models.Login;
using Microsoft.Win32;
using NUnit.Framework;

namespace JobSiteBeadTESTS
{
    public class Tests
    {
        [SetUp]
        public void Setup()
        {
        }

        [TestCase("")]
        [TestCase("abc")]
        [TestCase("abcde")]
        public void CheckRegist_ShortOrEmptyUsername_ReturnsError(string username)
        {
            RegistModel model = new RegistModel
            {
                UserName = username,
                Password = "Password123",
                PasswordAgain = "Password123"
            };

            string? result = RegistC.CheckRegist(model, false);

            Assert.That(result, Is.EqualTo("A felhasználónévnek legalább 6 karakternek kell lennie!"));
        }

        [TestCase("user123")]
        [TestCase("test_user")]
        [TestCase("user name")]
        public void CheckRegist_NonLetterUsername_ReturnsError(string username)
        {
            RegistModel model = new RegistModel
            {
                UserName = username,
                Password = "Password123",
                PasswordAgain = "Password123"
            };

            string? result = RegistC.CheckRegist(model, false);

            Assert.That(result, Is.EqualTo("A felhasználónév csak betűket tartalmazhat!"));
        }

        [Test]
        public void CheckRegist_ExistingUsername_ReturnsError()
        {
            RegistModel model = new RegistModel
            {
                UserName = "TestUser",
                Password = "Password123",
                PasswordAgain = "Password123"
            };

            string? result = RegistC.CheckRegist(model, true);

            Assert.That(result, Is.EqualTo("Ez a felhasználónév már foglalt!"));
        }

        [TestCase("1234567")]
        [TestCase("123456789012345678901")]
        public void CheckRegist_InvalidPasswordLength_ReturnsError(string password)
        {
            RegistModel model = new RegistModel
            {
                UserName = "ValidUser",
                Password = password,
                PasswordAgain = password
            };

            string? result = RegistC.CheckRegist(model, false);

            Assert.That(result, Is.EqualTo("A jelszónak 8 és 20 karakter között kell lennie!"));
        }

        [Test]
        public void CheckRegist_MismatchedPasswords_ReturnsError()
        {
            RegistModel model = new RegistModel
            {
                UserName = "ValidUser",
                Password = "Password123",
                PasswordAgain = "Different123"
            };

            string? result = RegistC.CheckRegist(model, false);

            Assert.That(result, Is.EqualTo("A két jelszó nem egyezik!"));
        }

        [Test]
        public void CheckRegist_ValidModel_ReturnsNull()
        {
            RegistModel model = new RegistModel
            {
                UserName = "ValidUser",
                Password = "Password123",
                PasswordAgain = "Password123"
            };

            string? result = RegistC.CheckRegist(model, false);

            Assert.That(result, Is.Null);
        }
    }
}