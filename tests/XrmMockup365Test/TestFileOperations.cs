using System;
using System.Linq;
using System.ServiceModel;
using System.Text;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using DG.XrmFramework.BusinessDomain.ServiceContext;
using Xunit;

namespace DG.XrmMockupTest
{
    public class TestFileOperations : UnitTestBase, IClassFixture<XrmMockupFixture>
    {
        public TestFileOperations(XrmMockupFixture fixture) : base(fixture) { }

        [Fact]
        public void TestSingleBlockFileUploadAndDownload()
        {
            // Arrange
            var email = new Email { Subject = "Test Email" };
            email.Id = orgAdminService.Create(email);

            var fileName = "test.txt";
            var fileAttributeName = "descriptionblobid";
            var fileContent = "Hello, World!";
            var fileData = Encoding.UTF8.GetBytes(fileContent);
            var mimeType = "text/plain";

            // Act - Initialize upload
            var initUploadRequest = new InitializeFileBlocksUploadRequest
            {
                Target = email.ToEntityReference(),
                FileName = fileName,
                FileAttributeName = fileAttributeName
            };
            var initUploadResponse = (InitializeFileBlocksUploadResponse)orgAdminService.Execute(initUploadRequest);

            // Assert - FileContinuationToken is not null
            var uploadToken = initUploadResponse.FileContinuationToken;
            Assert.NotNull(uploadToken);

            // Initializing an upload must not populate the file column before commit.
            var pendingRecord = orgAdminService.Retrieve(email.LogicalName, email.Id, new ColumnSet(fileAttributeName));
            Assert.Null(pendingRecord.GetAttributeValue<Guid?>(fileAttributeName));

            // Act - Upload single block
            var blockId = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
            var uploadBlockRequest = new UploadBlockRequest
            {
                FileContinuationToken = uploadToken,
                BlockId = blockId,
                BlockData = fileData
            };
            orgAdminService.Execute(uploadBlockRequest);

            // Act - Commit upload
            var commitRequest = new CommitFileBlocksUploadRequest
            {
                FileContinuationToken = uploadToken,
                BlockList = new string[] { blockId },
                MimeType = mimeType
            };
            var commitResponse = (CommitFileBlocksUploadResponse)orgAdminService.Execute(commitRequest);

            // Assert - FileId and FileSizeInBytes
            Assert.NotEqual(Guid.Empty, commitResponse.FileId);
            Assert.Equal(fileData.Length, commitResponse.FileSizeInBytes);

            // A fresh retrieve exposes the file identifier, not the file bytes.
            var uploadedRecord = orgAdminService.Retrieve(email.LogicalName, email.Id, new ColumnSet(fileAttributeName, "subject"));
            Assert.Equal(commitResponse.FileId, Assert.IsType<Guid>(uploadedRecord[fileAttributeName]));
            Assert.Equal(email.Subject, uploadedRecord.GetAttributeValue<string>("subject"));

            // The attachment row and the file column must refer to the same file.
            var attachment = orgAdminService.Retrieve("fileattachment", commitResponse.FileId,
                new ColumnSet("filename", "regardingfieldname", "objectid"));
            Assert.Equal(fileName, attachment.GetAttributeValue<string>("filename"));
            Assert.Equal(fileAttributeName, attachment.GetAttributeValue<string>("regardingfieldname"));
            Assert.Equal(email.ToEntityReference(), attachment.GetAttributeValue<EntityReference>("objectid"));

            // Act - Initialize download
            var initDownloadRequest = new InitializeFileBlocksDownloadRequest
            {
                Target = email.ToEntityReference(),
                FileAttributeName = fileAttributeName
            };
            var initDownloadResponse = (InitializeFileBlocksDownloadResponse)orgAdminService.Execute(initDownloadRequest);

            // Assert - FileName and FileSizeInBytes match
            Assert.Equal(fileName, initDownloadResponse.FileName);
            Assert.Equal(fileData.Length, initDownloadResponse.FileSizeInBytes);

            // Act - Download full file
            var downloadToken = initDownloadResponse.FileContinuationToken;
            var downloadBlockRequest = new DownloadBlockRequest
            {
                FileContinuationToken = downloadToken,
                Offset = 0,
                BlockLength = initDownloadResponse.FileSizeInBytes
            };
            var downloadBlockResponse = (DownloadBlockResponse)orgAdminService.Execute(downloadBlockRequest);

            // Assert - Downloaded data matches original
            Assert.Equal(fileData, downloadBlockResponse.Data);
            var downloadedContent = Encoding.UTF8.GetString(downloadBlockResponse.Data);
            Assert.Equal(fileContent, downloadedContent);
        }

        [Fact]
        public void TestMultiBlockFileUpload()
        {
            // Arrange
            var email = new Email { Subject = "Test Email Multi Block" };
            email.Id = orgAdminService.Create(email);

            var fileName = "multiblock.bin";
            var fileAttributeName = "descriptionblobid";
            var mimeType = "application/octet-stream";

            // Three blocks of data
            var block1Data = new byte[] { 1, 2, 3 };
            var block2Data = new byte[] { 4, 5, 6 };
            var block3Data = new byte[] { 7, 8, 9 };

            // Act - Initialize upload
            var initUploadRequest = new InitializeFileBlocksUploadRequest
            {
                Target = email.ToEntityReference(),
                FileName = fileName,
                FileAttributeName = fileAttributeName
            };
            var initUploadResponse = (InitializeFileBlocksUploadResponse)orgAdminService.Execute(initUploadRequest);
            var uploadToken = initUploadResponse.FileContinuationToken;

            // Upload three blocks
            var blockId1 = Convert.ToBase64String(BitConverter.GetBytes(1));
            var blockId2 = Convert.ToBase64String(BitConverter.GetBytes(2));
            var blockId3 = Convert.ToBase64String(BitConverter.GetBytes(3));

            orgAdminService.Execute(new UploadBlockRequest
            {
                FileContinuationToken = uploadToken,
                BlockId = blockId1,
                BlockData = block1Data
            });

            orgAdminService.Execute(new UploadBlockRequest
            {
                FileContinuationToken = uploadToken,
                BlockId = blockId2,
                BlockData = block2Data
            });

            orgAdminService.Execute(new UploadBlockRequest
            {
                FileContinuationToken = uploadToken,
                BlockId = blockId3,
                BlockData = block3Data
            });

            // Commit with blocks in correct order
            var commitRequest = new CommitFileBlocksUploadRequest
            {
                FileContinuationToken = uploadToken,
                BlockList = new string[] { blockId1, blockId2, blockId3 },
                MimeType = mimeType
            };
            var commitResponse = (CommitFileBlocksUploadResponse)orgAdminService.Execute(commitRequest);

            // Assert - FileSizeInBytes equals 9
            Assert.Equal(9, commitResponse.FileSizeInBytes);

            // Download and verify assembled data
            var initDownloadRequest = new InitializeFileBlocksDownloadRequest
            {
                Target = email.ToEntityReference(),
                FileAttributeName = fileAttributeName
            };
            var initDownloadResponse = (InitializeFileBlocksDownloadResponse)orgAdminService.Execute(initDownloadRequest);

            var downloadBlockRequest = new DownloadBlockRequest
            {
                FileContinuationToken = initDownloadResponse.FileContinuationToken,
                Offset = 0,
                BlockLength = initDownloadResponse.FileSizeInBytes
            };
            var downloadBlockResponse = (DownloadBlockResponse)orgAdminService.Execute(downloadBlockRequest);

            // Assert - Downloaded data is {1,2,3,4,5,6,7,8,9}
            var expectedData = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            Assert.Equal(expectedData, downloadBlockResponse.Data);
        }

        [Fact]
        public void TestMultiBlockDownloadWithOffset()
        {
            // Arrange - Upload a file with known data
            var email = new Email { Subject = "Test Email Offset Download" };
            email.Id = orgAdminService.Create(email);

            var fileName = "offset.bin";
            var fileAttributeName = "descriptionblobid";
            var mimeType = "application/octet-stream";
            var fileData = new byte[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };

            // Upload the file
            var initUploadRequest = new InitializeFileBlocksUploadRequest
            {
                Target = email.ToEntityReference(),
                FileName = fileName,
                FileAttributeName = fileAttributeName
            };
            var initUploadResponse = (InitializeFileBlocksUploadResponse)orgAdminService.Execute(initUploadRequest);

            var blockId = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
            orgAdminService.Execute(new UploadBlockRequest
            {
                FileContinuationToken = initUploadResponse.FileContinuationToken,
                BlockId = blockId,
                BlockData = fileData
            });

            orgAdminService.Execute(new CommitFileBlocksUploadRequest
            {
                FileContinuationToken = initUploadResponse.FileContinuationToken,
                BlockList = new string[] { blockId },
                MimeType = mimeType
            });

            // Act - Initialize download
            var initDownloadRequest = new InitializeFileBlocksDownloadRequest
            {
                Target = email.ToEntityReference(),
                FileAttributeName = fileAttributeName
            };
            var initDownloadResponse = (InitializeFileBlocksDownloadResponse)orgAdminService.Execute(initDownloadRequest);
            var downloadToken = initDownloadResponse.FileContinuationToken;

            var half = (int)(initDownloadResponse.FileSizeInBytes / 2);

            // Download first half
            var downloadFirstHalfRequest = new DownloadBlockRequest
            {
                FileContinuationToken = downloadToken,
                Offset = 0,
                BlockLength = half
            };
            var firstHalfResponse = (DownloadBlockResponse)orgAdminService.Execute(downloadFirstHalfRequest);

            // Download second half
            var downloadSecondHalfRequest = new DownloadBlockRequest
            {
                FileContinuationToken = downloadToken,
                Offset = half,
                BlockLength = half
            };
            var secondHalfResponse = (DownloadBlockResponse)orgAdminService.Execute(downloadSecondHalfRequest);

            // Assert - Both parts combine to original data
            var combinedData = firstHalfResponse.Data.Concat(secondHalfResponse.Data).ToArray();
            Assert.Equal(fileData, combinedData);
        }

        [Fact]
        public void TestUploadBlocksCopyReusedBuffer()
        {
            var email = new Email { Subject = "Reused upload buffer" };
            email.Id = orgAdminService.Create(email);
            var fileAttributeName = "descriptionblobid";
            var initializeResponse = (InitializeFileBlocksUploadResponse)orgAdminService.Execute(
                new InitializeFileBlocksUploadRequest
                {
                    Target = email.ToEntityReference(),
                    FileAttributeName = fileAttributeName,
                    FileName = "reused-buffer.bin"
                });

            var firstBlockId = Convert.ToBase64String(BitConverter.GetBytes(1));
            var secondBlockId = Convert.ToBase64String(BitConverter.GetBytes(2));
            var buffer = new byte[] { 1, 2, 3 };
            var uploadRequest = new UploadBlockRequest
            {
                FileContinuationToken = initializeResponse.FileContinuationToken,
                BlockId = firstBlockId,
                BlockData = buffer
            };
            orgAdminService.Execute(uploadRequest);

            // Reuse both the request and its buffer, as a streaming upload can do.
            buffer[0] = 4;
            buffer[1] = 5;
            buffer[2] = 6;
            uploadRequest.BlockId = secondBlockId;
            orgAdminService.Execute(uploadRequest);
            Array.Clear(buffer, 0, buffer.Length);

            var commitResponse = (CommitFileBlocksUploadResponse)orgAdminService.Execute(
                new CommitFileBlocksUploadRequest
                {
                    FileContinuationToken = initializeResponse.FileContinuationToken,
                    BlockList = new[] { firstBlockId, secondBlockId },
                    FileName = "reused-buffer.bin",
                    MimeType = "application/octet-stream"
                });
            Assert.Equal(6, commitResponse.FileSizeInBytes);

            var downloadResponse = (InitializeFileBlocksDownloadResponse)orgAdminService.Execute(
                new InitializeFileBlocksDownloadRequest
                {
                    Target = email.ToEntityReference(),
                    FileAttributeName = fileAttributeName
                });
            var blockResponse = (DownloadBlockResponse)orgAdminService.Execute(new DownloadBlockRequest
            {
                FileContinuationToken = downloadResponse.FileContinuationToken,
                Offset = 0,
                BlockLength = downloadResponse.FileSizeInBytes
            });
            Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6 }, blockResponse.Data);
        }

        [Fact]
        public void TestFailedCommitDoesNotPopulateFileColumn()
        {
            var email = new Email { Subject = "Failed upload" };
            email.Id = orgAdminService.Create(email);
            var fileAttributeName = "descriptionblobid";
            var initializeResponse = (InitializeFileBlocksUploadResponse)orgAdminService.Execute(
                new InitializeFileBlocksUploadRequest
                {
                    Target = email.ToEntityReference(),
                    FileAttributeName = fileAttributeName,
                    FileName = "failed.bin"
                });

            Assert.Throws<FaultException>(() => orgAdminService.Execute(new CommitFileBlocksUploadRequest
            {
                FileContinuationToken = initializeResponse.FileContinuationToken,
                BlockList = new[] { Convert.ToBase64String(Guid.NewGuid().ToByteArray()) },
                FileName = "failed.bin",
                MimeType = "application/octet-stream"
            }));

            var record = orgAdminService.Retrieve(email.LogicalName, email.Id, new ColumnSet(fileAttributeName));
            Assert.Null(record.GetAttributeValue<Guid?>(fileAttributeName));
        }

        [Fact]
        public void TestUploadBlockExceedingMaxChunkSizeThrows()
        {
            // Arrange
            var email = new Email { Subject = "Test Email Chunk Size" };
            email.Id = orgAdminService.Create(email);

            var initUploadRequest = new InitializeFileBlocksUploadRequest
            {
                Target = email.ToEntityReference(),
                FileName = "large.bin",
                FileAttributeName = "descriptionblobid"
            };
            var initUploadResponse = (InitializeFileBlocksUploadResponse)orgAdminService.Execute(initUploadRequest);
            var uploadToken = initUploadResponse.FileContinuationToken;

            // Create a block larger than 4 MB (5 MB)
            var oversizedBlock = new byte[5 * 1024 * 1024];

            var uploadBlockRequest = new UploadBlockRequest
            {
                FileContinuationToken = uploadToken,
                BlockId = Convert.ToBase64String(Guid.NewGuid().ToByteArray()),
                BlockData = oversizedBlock
            };

            // Act & Assert
            var exception = Assert.Throws<FaultException>(() => orgAdminService.Execute(uploadBlockRequest));
            Assert.Contains("Maximum chunk size supported: 4 MB", exception.Message);
        }

        [Fact]
        public void TestInvalidUploadTokenThrows()
        {
            // Arrange
            var invalidToken = Guid.NewGuid().ToString();

            // Act & Assert
            var uploadBlockRequest = new UploadBlockRequest
            {
                FileContinuationToken = invalidToken,
                BlockId = "block1",
                BlockData = new byte[] { 1, 2, 3 }
            };

            var exception = Assert.Throws<FaultException>(() => orgAdminService.Execute(uploadBlockRequest));
            Assert.Contains("Invalid or expired file continuation token", exception.Message);
        }

        [Fact]
        public void TestInvalidDownloadTokenThrows()
        {
            // Arrange
            var invalidToken = Guid.NewGuid().ToString();

            // Act & Assert
            var downloadBlockRequest = new DownloadBlockRequest
            {
                FileContinuationToken = invalidToken,
                Offset = 0,
                BlockLength = 100
            };

            var exception = Assert.Throws<FaultException>(() => orgAdminService.Execute(downloadBlockRequest));
            Assert.Contains("Invalid or expired file continuation token", exception.Message);
        }

        [Fact]
        public void TestDownloadNonExistentFileThrows()
        {
            // Arrange - Create email but don't upload any file
            var email = new Email { Subject = "Test Email No File" };
            email.Id = orgAdminService.Create(email);

            // Act & Assert
            var initDownloadRequest = new InitializeFileBlocksDownloadRequest
            {
                Target = email.ToEntityReference(),
                FileAttributeName = "descriptionblobid"
            };

            var exception = Assert.Throws<FaultException>(() => orgAdminService.Execute(initDownloadRequest));
            Assert.Contains("No file attachment found", exception.Message);
        }
    }
}
