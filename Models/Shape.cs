namespace WhiteBoardMVP.Models;

public record Shape(Guid Id, string? Type, double X, double Y, double[]? Points,
    double Width, double Height, double Radius, string? Text, string Color);
