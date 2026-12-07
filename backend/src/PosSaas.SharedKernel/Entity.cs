// Base type for every persisted entity; global (non-company) entities such as Company and User use it directly.
namespace PosSaas.SharedKernel;

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
