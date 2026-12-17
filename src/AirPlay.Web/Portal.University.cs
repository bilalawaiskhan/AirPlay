using Microsoft.EntityFrameworkCore;

namespace AirPlay.Web;

public partial class Portal
{
    string cardNumbers = "";
    Task SubmitFutsalCards(int key) => Change("Futsal cards submitted", $"Booking #{key}", async (db, p) =>
    {
        var numbers = cardNumbers.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        await UniversityWorkflows.AddFutsalCards(db, p, key, numbers);
        cardNumbers = "";
    });
    Task VerifyUniversityCard(int key, bool verified) => Change(verified ? "University card verified" : "University card rejected", key.ToString(),
        (db, p) => UniversityWorkflows.VerifyCard(db, p, key, verified));
    Task RequestBasketball() => Change("Basketball requested", id, UniversityWorkflows.RequestBasketball);
    Task IssueBasketball(int key) => Change("Basketball issued", key.ToString(), (db, p) => UniversityWorkflows.IssueBasketball(db, p, key));
    Task VerifyBasketballCard(int key) => Change("Basketball card verified", key.ToString(), (db, p) => UniversityWorkflows.VerifyBasketballCard(db, p, key));
    Task SignBasketballRegister(int key) => Change("Basketball register signed", key.ToString(), (db, p) => UniversityWorkflows.RecordRegisterSignature(db, p, key));
    Task ReturnBasketball(int key) => Change("Basketball returned", key.ToString(), (db, p) => UniversityWorkflows.ReturnBasketball(db, p, key));
    Task SaveBasketballStock() => Change("Basketball stock", basketballTotal.ToString(), (db, p) => UniversityWorkflows.SetBasketballStock(db, p, basketballTotal), true, basketballTotal.ToString());
    Task SetManager(string accountId, bool enabled) => Change(enabled ? "Court manager authorized" : "Court manager removed", accountId,
        (db, p) => UniversityWorkflows.SetManager(db, p, accountId, enabled), true);
}
