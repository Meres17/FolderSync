namespace FolderSync.Tests.Domain.ValueObjects
{
    public class BackupGroupTests
    {
        [Theory]
        [InlineData("cpcimo", "cpcimo")]
        [InlineData("  站台A_測試機  ", "站台A_測試機")]
        [InlineData("v1.2-web", "v1.2-web")]
        public void Constructor_名稱可當資料夾名稱_保留去除前後空白的名稱(string name, string expected)
        {
            // arrange & act
            var result = new BackupGroup(name);

            // assert
            Assert.Equal(expected, result.名稱);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_名稱空白_拋出例外(string name)
        {
            // arrange & act
            var ex = Assert.Throws<DomainException>(() => new BackupGroup(name));

            // assert
            Assert.Equal("備份分組名稱不可空白", ex.Message);
        }

        [Theory]
        [InlineData(@"a\b", @"\")]
        [InlineData("a/b", "/")]
        [InlineData("C:", ":")]
        [InlineData("web*", "*")]
        [InlineData("a|b", "|")]
        public void Constructor_名稱含無效符號_拋出例外指出名稱與符號(string name, string invalidChar)
        {
            // arrange & act
            var ex = Assert.Throws<DomainException>(() => new BackupGroup(name));

            // assert
            Assert.Equal($"備份分組名稱「{name}」有無效符號「{invalidChar}」", ex.Message);
        }

        [Theory]
        [InlineData(".")]
        [InlineData("..")]
        [InlineData("web.")]
        public void Constructor_名稱以句點結尾_拋出例外(string name)
        {
            // arrange & act
            var ex = Assert.Throws<DomainException>(() => new BackupGroup(name));

            // assert
            Assert.Equal($"備份分組名稱「{name}」不可以句點結尾", ex.Message);
        }
    }
}
