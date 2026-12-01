namespace FolderSync.Tests.Domain.ValueObjects
{
    public class UpdatePlanTests
    {
        [Fact]
        public void WithoutDeletes_移除刪除檔案_保留新增與內容不同()
        {
            // arrange
            var sut = CreatePlan(Added("add.txt"), Deleted("del.txt"), Changed("diff.txt"));

            // act
            var result = sut.WithoutDeletes();

            // assert
            Assert.Equal(new[] { "add.txt", "diff.txt" }, result.變更.Select(x => x.相對路徑));
        }

        [Fact]
        public void WithoutDeletes_略過清單與路徑不變()
        {
            // arrange
            var sut = CreatePlan(Deleted("del.txt"));

            // act
            var result = sut.WithoutDeletes();

            // assert
            Assert.Empty(result.變更);
            Assert.Same(sut.略過, result.略過);
            Assert.Equal(sut.來源, result.來源);
            Assert.Equal(sut.目標, result.目標);
        }

        private static UpdatePlan CreatePlan(params FileStatus[] changes)
        {
            return new UpdatePlan("src", "dst", changes, new[] { Added("skip.config") });
        }

        private static FileStatus Added(string path)
        {
            return new FileStatus(path, "src\\" + path, null, null, null, sameContent: false);
        }

        private static FileStatus Deleted(string path)
        {
            return new FileStatus(path, null, null, "dst\\" + path, null, sameContent: false);
        }

        private static FileStatus Changed(string path)
        {
            return new FileStatus(path, "src\\" + path, null, "dst\\" + path, null, sameContent: false);
        }
    }
}
