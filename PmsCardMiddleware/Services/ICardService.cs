using PmsCardMiddleware.Models;

namespace PmsCardMiddleware.Services;

public interface ICardService
{
    SdkHealthResult CheckSdk();
    CardIssueResult IssueGuestCard(CardIssueRequest request);
}
