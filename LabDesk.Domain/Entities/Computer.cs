using LabDesk.Domain.Enums;

namespace LabDesk.Domain.Entities;

public class Computer
{
    public int Id { get; private set; }
    public string AssetCode { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Specifications { get; private set; } = "";
    public ComputerStatus Status { get; private set; }
    public int LabRoomId { get; private set; }
    public string QrToken { get; private set; } = "";

    private Computer() { }

    public Computer(string assetCode, string name, string specifications, int labRoomId)
    {
        if (string.IsNullOrWhiteSpace(assetCode))
            throw new ArgumentException("Asset code is required.");

        AssetCode = assetCode;
        Name = name;
        Specifications = specifications;
        LabRoomId = labRoomId;
        Status = ComputerStatus.Active;
        QrToken = Guid.NewGuid().ToString("N");
    }

    public void ChangeStatus(ComputerStatus status) => Status = status;
}