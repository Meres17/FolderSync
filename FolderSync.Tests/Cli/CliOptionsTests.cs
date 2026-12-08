using FolderSyncCli.Commands;

namespace FolderSync.Tests.Cli
{
    public class CliOptionsTests
    {
        private const string Src = @"C:\deploy\src";
        private const string Dst = @"C:\deploy\dst";

        [Fact]
        public void Parse_只給必要參數_套用預設值()
        {
            // arrange
            var args = new[] { "apply", "--src", Src, "--dest", Dst };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Equal(new CliOptions(CliCommand.Apply, Src, Dst, SyncMode.資料夾, false, CliOptions.LatestBackup, null), result);
        }

        [Fact]
        public void Parse_指令與參數不分大小寫_mode_site_對應站台()
        {
            // arrange
            var args = new[] { "APPLY", "--SRC", Src, "--Dest", Dst, "--mode", "Site", "--no-delete" };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Equal(CliCommand.Apply, result.Command);
            Assert.Equal(SyncMode.站台, result.Mode);
            Assert.True(result.NoDelete);
        }

        [Fact]
        public void Parse_rollback指定備份名稱_保留名稱()
        {
            // arrange
            var args = new[] { "rollback", "--src", Src, "--dest", Dst, "--backup", "20261201_101537" };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Equal("20261201_101537", result.Backup);
        }

        [Theory]
        [InlineData("apply")]
        [InlineData("rollback")]
        public void Parse_指定備份分組_保留分組名稱(string command)
        {
            // arrange
            var args = new[] { command, "--src", Src, "--dest", Dst, "--backup-group", "cpcimo" };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Equal(new BackupGroup("cpcimo"), result.BackupGroup);
        }

        [Fact]
        public void Parse_未指定備份分組_分組為null()
        {
            // arrange
            var args = new[] { "apply", "--src", Src, "--dest", Dst };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Null(result.BackupGroup);
        }

        [Theory]
        [InlineData("plan")]
        [InlineData("apply")]
        public void Parse_指定忽略清單_以分號拆開並去除空白與空項目(string command)
        {
            // arrange
            var args = new[] { command, "--src", Src, "--dest", Dst, "--ignore-files", "web.config; *.pdb ;", "--ignore-folders", "logs;temp" };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Equal(new[] { "web.config", "*.pdb" }, result.Settings!.IgnoreFiles);
            Assert.Equal(new[] { "logs", "temp" }, result.Settings.IgnoreFolders);
        }

        [Fact]
        public void Parse_只指定忽略資料夾_檔名清單為null表示沿用設定檔()
        {
            // arrange
            var args = new[] { "apply", "--src", Src, "--dest", Dst, "--ignore-folders", "logs" };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Null(result.Settings!.IgnoreFiles);
            Assert.Equal(new[] { "logs" }, result.Settings.IgnoreFolders);
        }

        [Fact]
        public void Parse_忽略清單只給分號_為空清單表示不忽略任何檔案()
        {
            // arrange
            var args = new[] { "apply", "--src", Src, "--dest", Dst, "--ignore-files", ";" };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Empty(result.Settings!.IgnoreFiles!);
        }

        [Fact]
        public void Parse_未指定任何設定參數_為null表示完全依設定檔()
        {
            // arrange
            var args = new[] { "apply", "--src", Src, "--dest", Dst };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Null(result.Settings);
        }

        [Fact]
        public void Parse_apply指定站台等待與保留份數_保留數值且忽略清單為null()
        {
            // arrange
            var args = new[] { "apply", "--src", Src, "--dest", Dst, "--site-delay", "3000", "--retention", "0" };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Equal(3000, result.Settings!.SiteDelay);
            Assert.Equal(0, result.Settings.RetentionCount);
            Assert.Null(result.Settings.IgnoreFiles);
            Assert.Null(result.Settings.IgnoreFolders);
        }

        [Fact]
        public void Parse_rollback指定站台等待_保留數值()
        {
            // arrange
            var args = new[] { "rollback", "--src", Src, "--dest", Dst, "--site-delay", "8000" };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Equal(8000, result.Settings!.SiteDelay);
        }

        [Fact]
        public void Parse_路徑結尾斜線與相對路徑_轉成完整路徑並去掉結尾斜線()
        {
            // arrange
            var args = new[] { "plan", "--src", @"C:\deploy\src\", "--dest", "dst" };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Equal(Src, result.Source);
            Assert.Equal(Path.GetFullPath("dst"), result.Dest);
        }

        [Theory]
        [InlineData(new string[0], "缺少指令（plan／apply／rollback）")]
        [InlineData(new[] { "deploy" }, "不認得的指令：deploy")]
        [InlineData(new[] { "plan", "--src", Src }, "缺少必要參數：--dest")]
        [InlineData(new[] { "plan", "--src", Src, "--dest", Dst, "--mode", "site" }, "此指令不支援參數：--mode")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--backup", "x" }, "此指令不支援參數：--backup")]
        [InlineData(new[] { "rollback", "--src", Src, "--dest", Dst, "--no-delete" }, "此指令不支援參數：--no-delete")]
        [InlineData(new[] { "plan", "--src", Src, "--src", Src, "--dest", Dst }, "參數重複：--src")]
        [InlineData(new[] { "plan", "--src", "--dest", Dst }, "參數缺少值：--src")]
        [InlineData(new[] { "plan", "--src", Src, "--dest" }, "參數缺少值：--dest")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--mode", "web" }, "--mode 只接受 folder 或 site：web")]
        [InlineData(new[] { "plan", "--src", Src, "--dest", Dst, "--backup-group", "x" }, "此指令不支援參數：--backup-group")]
        [InlineData(new[] { "rollback", "--src", Src, "--dest", Dst, "--ignore-files", "a.txt" }, "此指令不支援參數：--ignore-files")]
        [InlineData(new[] { "rollback", "--src", Src, "--dest", Dst, "--ignore-folders", "logs" }, "此指令不支援參數：--ignore-folders")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--ignore-folders" }, "參數缺少值：--ignore-folders")]
        [InlineData(new[] { "plan", "--src", Src, "--dest", Dst, "--site-delay", "0" }, "此指令不支援參數：--site-delay")]
        [InlineData(new[] { "plan", "--src", Src, "--dest", Dst, "--retention", "5" }, "此指令不支援參數：--retention")]
        [InlineData(new[] { "rollback", "--src", Src, "--dest", Dst, "--retention", "5" }, "此指令不支援參數：--retention")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--site-delay", "5s" }, "--site-delay 只接受 0 以上的整數：5s")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--site-delay", "-1" }, "--site-delay 只接受 0 以上的整數：-1")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--retention", "1.5" }, "--retention 只接受 0 以上的整數：1.5")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--ignore-folders", "logs;sub/old" }, "--ignore-folders：「sub/old」有無效符號「/」")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--ignore-folders", "log*" }, "--ignore-folders：「log*」有無效符號「*」")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--ignore-files", "a|b.txt" }, "--ignore-files：「a|b.txt」有無效符號「|」")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--backup-group" }, "參數缺少值：--backup-group")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--backup-group", "a/b" }, "--backup-group：備份分組名稱「a/b」有無效符號「/」")]
        [InlineData(new[] { "apply", "--src", Src, "--dest", Dst, "--backup-group", " " }, "--backup-group：備份分組名稱不可空白")]
        public void Parse_參數不合法_拋出CliArgumentException並說明原因(string[] args, string expected)
        {
            // act
            var ex = Assert.Throws<CliArgumentException>(() => CliOptions.Parse(args));

            // assert
            Assert.Equal(expected, ex.Message);
        }

        [Fact]
        public void Parse_config檔案不存在_拋出CliArgumentException()
        {
            // arrange
            var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            var args = new[] { "plan", "--src", Src, "--dest", Dst, "--config", missing };

            // act
            var ex = Assert.Throws<CliArgumentException>(() => CliOptions.Parse(args));

            // assert
            Assert.Equal($"找不到設定檔：{missing}", ex.Message);
        }

        [Fact]
        public void Parse_config檔案存在_回傳完整路徑()
        {
            // arrange
            var config = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(config, "{}");
            var args = new[] { "plan", "--src", Src, "--dest", Dst, "--config", config };

            // act
            var result = CliOptions.Parse(args);

            // assert
            Assert.Equal(config, result.ConfigPath);
        }

        [Theory]
        [InlineData("help", true)]
        [InlineData("--help", true)]
        [InlineData("-h", true)]
        [InlineData("/?", true)]
        [InlineData("plan", false)]
        public void IsHelp_依參數判斷是否為說明(string arg, bool expected)
        {
            // act
            var result = CliOptions.IsHelp(arg);

            // assert
            Assert.Equal(expected, result);
        }
    }
}
