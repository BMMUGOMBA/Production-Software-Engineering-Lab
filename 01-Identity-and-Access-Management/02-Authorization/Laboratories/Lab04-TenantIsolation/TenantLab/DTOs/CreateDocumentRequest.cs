namespace ClaimsLab.DTOs;

public record CreateDocumentRequest(
    string? Title,
    string? Content
);