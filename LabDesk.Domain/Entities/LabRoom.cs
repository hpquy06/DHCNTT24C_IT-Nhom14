namespace LabDesk.Domain.Entities;

public class LabRoom
{
    public int Id { get; private set; }
    public string RoomCode { get; private set; } = "";
    public string Building { get; private set; } = "";
    public int Capacity { get; private set; }

    private LabRoom() { } // cho EF Core

    public LabRoom(string roomCode, string building, int capacity)
    {
        if (string.IsNullOrWhiteSpace(roomCode))
            throw new ArgumentException("Room code is required.");
        if (capacity <= 0)
            throw new ArgumentException("Capacity must be positive.");

        RoomCode = roomCode;
        Building = building;
        Capacity = capacity;
    }
}