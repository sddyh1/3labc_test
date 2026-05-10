using Moq;
using NUnit.Framework;
using System.Timers;
using TriangleLib;

namespace TriangleTests
{
    [TestFixture]
    public class TriangleControllerTests
    {
        [Test]
        public void Controller_NewData_CalculatesAndAddsToRepository()
        {
            var userInput = new Mock<IUserInput>();
            userInput.Setup(u => u.GetSides()).Returns(("3", "4", "5"));
            var repo = new InMemoryTriangleRepository();
            var email = new Mock<IEmailSender>();
            var controller = new TriangleController(userInput.Object, repo, email.Object);

            var result = controller.Run();

            Assert.That(result.Type, Is.EqualTo("разносторонний"));
            Assert.That(repo.Get("3", "4", "5"), Is.Not.Null.And.Property("Type").EqualTo("разносторонний"));
            email.Verify(e => e.Send(It.Is<string>(s => s.Contains("разносторонний"))), Times.Once);
        }

        [Test]
        public void Controller_ExistingData_ReturnsFromRepositoryWithoutAdding()
        {
            var repo = new InMemoryTriangleRepository();
            repo.Add(new TriangleRecord { SideA = "2", SideB = "2", SideC = "3", Type = "равнобедренный" });
            var userInput = new Mock<IUserInput>();
            userInput.Setup(u => u.GetSides()).Returns(("2", "2", "3"));
            var email = new Mock<IEmailSender>();
            var mockRepo = new Mock<ITriangleRepository>();
            mockRepo.Setup(r => r.Get("2", "2", "3")).Returns(new TriangleRecord { Type = "равнобедренный" });
            var controller = new TriangleController(userInput.Object, mockRepo.Object, email.Object);

            var result = controller.Run();

            Assert.That(result.Type, Is.EqualTo("равнобедренный"));
            mockRepo.Verify(r => r.Add(It.IsAny<TriangleRecord>()), Times.Never);
            email.Verify(e => e.Send(It.Is<string>(s => s.Contains("равнобедренный"))), Times.Once);
        }

        [Test]
        public void Controller_InvalidInput_ReturnsErrorAndAddsRecord()
        {
            var userInput = new Mock<IUserInput>();
            userInput.Setup(u => u.GetSides()).Returns(("abc", "4", "5"));
            var repo = new InMemoryTriangleRepository();
            var email = new Mock<IEmailSender>();
            var controller = new TriangleController(userInput.Object, repo, email.Object);

            var result = controller.Run();

            Assert.That(result.Type, Is.Empty);
            var record = repo.Get("abc", "4", "5");
            Assert.That(record, Is.Not.Null);
            Assert.That(record.Type, Is.Empty);
            Assert.That(record.ErrorMessage, Is.EqualTo("Нечисловые данные"));
            email.Verify(e => e.Send(It.Is<string>(s => s.Contains("Ошибка"))), Times.Once);
        }

        [Test]
        public void Controller_WhenNoRecord_CallsAddOnce()
        {
            var userInput = new Mock<IUserInput>();
            userInput.Setup(u => u.GetSides()).Returns(("7", "8", "9"));
            var mockRepo = new Mock<ITriangleRepository>();
            mockRepo.Setup(r => r.Get("7", "8", "9")).Returns((TriangleRecord?)null);
            var email = new Mock<IEmailSender>();
            var controller = new TriangleController(userInput.Object, mockRepo.Object, email.Object);

            var result = controller.Run();

            Assert.That(result.Type, Is.EqualTo("разносторонний"));
            mockRepo.Verify(r => r.Add(It.Is<TriangleRecord>(rec =>
                rec.SideA == "7" && rec.SideB == "8" && rec.SideC == "9" && rec.Type == "разносторонний")), Times.Once);
            email.Verify(e => e.Send(It.IsAny<string>()), Times.Once);
        }

        [Test]
        public void Controller_NullInput_DoesNotThrowAndReturnsError()
        {
            var userInput = new Mock<IUserInput>();
            userInput.Setup(u => u.GetSides()).Returns((null, "4", "5"));
            var repo = new InMemoryTriangleRepository();
            var email = new Mock<IEmailSender>();
            var controller = new TriangleController(userInput.Object, repo, email.Object);

            var result = controller.Run();

            Assert.That(result.Type, Is.Empty);
            var record = repo.Get(null, "4", "5");
            Assert.That(record.ErrorMessage, Is.EqualTo("Нечисловые данные"));
        }
    }
}