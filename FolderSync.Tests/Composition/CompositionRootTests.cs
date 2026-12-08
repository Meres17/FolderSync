using FolderSyncCli.Commands;
using FolderSyncCli.Composition;
using FolderSyncApp.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace FolderSync.Tests.Composition
{
    /// <summary>
    /// 組裝根的現況：建置時驗證每個註冊的相依都解析得到（少註冊一項會在這裡失敗，而不是程式啟動才發現）。
    /// WinForms 版目標框架為 net10.0-windows，測試專案無法參考，改以建置與啟動確認。
    /// </summary>
    public class CompositionRootTests
    {
        private static readonly ServiceProviderOptions Validate = new() { ValidateOnBuild = true, ValidateScopes = true };

        [Fact]
        public void AddFolderSync_GUI組裝_所有註冊皆可解析並建出核心服務()
        {
            // arrange
            var services = new ServiceCollection().AddFolderSync();

            // act
            using var provider = services.BuildServiceProvider(Validate);

            // assert
            Assert.NotNull(provider.GetRequiredService<FolderSyncService>());
            Assert.NotNull(provider.GetRequiredService<AppSettingsService>());
        }

        [Fact]
        public void AddFolderSyncCli_CLI組裝_所有註冊皆可解析並建出執行器()
        {
            // arrange
            var services = new ServiceCollection().AddFolderSyncCli(configPath: null);

            // act
            using var provider = services.BuildServiceProvider(Validate);

            // assert
            Assert.NotNull(provider.GetRequiredService<CliRunner>());
        }

        [Fact]
        public void AddFolderSyncCli_指定備份分組_所有註冊皆可解析並建出執行器()
        {
            // arrange
            var services = new ServiceCollection().AddFolderSyncCli(configPath: null, new BackupGroup("cpcimo"));

            // act
            using var provider = services.BuildServiceProvider(Validate);

            // assert
            Assert.NotNull(provider.GetRequiredService<CliRunner>());
            Assert.Equal(new BackupGroup("cpcimo"), provider.GetService<BackupGroup>());
        }

        [Fact]
        public void AddFolderSyncCli_指定命令列設定_目前設定為命令列給的值()
        {
            // arrange
            var settings = new SettingsOverride(new[] { "only.txt" }, new[] { "onlyfolder" }, 1234, 7);
            var services = new ServiceCollection().AddFolderSyncCli(configPath: null, settings: settings);

            // act
            using var provider = services.BuildServiceProvider(Validate);
            var result = provider.GetRequiredService<AppSettingsProvider>().Current;

            // assert
            Assert.Equal(new[] { "only.txt" }, result.IgnoreFiles);
            Assert.Equal(new[] { "onlyfolder" }, result.IgnoreFolders);
            Assert.Equal(1234, result.SiteDelay);
            Assert.Equal(7, result.RetentionCount);
        }
    }
}
