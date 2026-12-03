using FolderSyncApp.Helpers;

namespace FolderSync.Tests.App
{
    public class ErrorTextTests
    {
        [Fact]
        public void Of_業務錯誤_照原樣顯示不補話()
        {
            // act
            var result = ErrorText.Of(new DomainException("請選擇新版資料夾"));

            // assert
            Assert.Equal("請選擇新版資料夾", result);
        }

        [Fact]
        public void Of_沒有權限_補上用系統管理員身分開啟()
        {
            // act
            var result = ErrorText.Of(new UnauthorizedAccessException("拒絕存取"));

            // assert
            Assert.Equal($"拒絕存取\n{ErrorText.NoPermission}", result);
        }

        [Fact]
        public void Of_一般檔案錯誤_補上關閉相關程式()
        {
            // act
            var result = ErrorText.Of(new IOException("磁碟錯誤"));

            // assert
            Assert.Equal($"磁碟錯誤\n{ErrorText.FileInUse}", result);
        }

        [Fact]
        public void Of_檔案被占用_只請截圖回報_不與原訊息的提示矛盾()
        {
            // act
            var result = ErrorText.Of(new FileLockedException("dst\\a.dll").WithHint("請改用站台更新"));

            // assert
            Assert.EndsWith($"請改用站台更新\n{ErrorText.AskOwner}", result);
            Assert.DoesNotContain(ErrorText.FileInUse, result);
        }

        [Fact]
        public void Of_其他錯誤_請截圖給負責人()
        {
            // act
            var result = ErrorText.Of(new InvalidOperationException("未預期"));

            // assert
            Assert.Equal($"未預期\n{ErrorText.AskOwner}", result);
        }

        [Fact]
        public void Of_非套用階段_不說已自動還原()
        {
            // act
            var result = ErrorText.Of(new IOException("磁碟錯誤"));

            // assert
            Assert.DoesNotContain(ErrorText.RolledBack, result);
        }

        [Fact]
        public void OfUpdate_套用失敗_說明已自動還原並補下一步()
        {
            // act
            var result = ErrorText.OfUpdate(new UnauthorizedAccessException("拒絕存取"));

            // assert
            Assert.Equal($"拒絕存取\n{ErrorText.RolledBack}{ErrorText.NoPermission}", result);
        }

        [Fact]
        public void OfUpdate_自動還原也失敗_引導手動還原()
        {
            // arrange
            var ex = new AggregateException("套用失敗後自動還原也失敗", new IOException("a"), new IOException("b"));

            // act
            var result = ErrorText.OfUpdate(ex);

            // assert
            Assert.EndsWith(ErrorText.RollbackFailed, result);
            Assert.DoesNotContain(ErrorText.RolledBack, result);
        }

        [Fact]
        public void OfUpdate_業務錯誤_照原樣顯示()
        {
            // act
            var result = ErrorText.OfUpdate(new DomainException("沒有需要更新的檔案"));

            // assert
            Assert.Equal("沒有需要更新的檔案", result);
        }
    }
}
