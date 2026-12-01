namespace BuildingBlocks.Exceptions;

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
    public ConflictException(string name, object key) : base($"Entity \"{name}\" ({key}) bị xung đột rồi sếp ơi!") { }
}