using GestionHospitaliere.Exceptions;

namespace GestionHospitaliere.Models;

// Prescription de médicaments rédigée par un médecin. Une consultation peut produire
// plusieurs ordonnances. Une ordonnance émise n'est plus modifiable (RG-CON-11) :
// elle peut seulement être annulée par son médecin, ou délivrée par le pharmacien

public class Ordonnance : Entite
{
    public Guid ConsultationId { get; set; }
    public DateTime DateEmission { get; set; } = DateTime.UtcNow;
    public StatutOrdonnance Statut { get; set; } = StatutOrdonnance.Emise;

    // Pharmacien qui a délivré l'ordonnance (renseigné si et seulement si le statut est Delivree)
    public Guid? DelivreeParId { get; set; }
    public DateTime? DateDelivrance { get; set; }

    // Lignes de l'ordonnance : composition, elles n'existent pas sans leur ordonnance
    public List<LigneOrdonnance> Lignes { get; set; } = new();

    // Annule l'ordonnance, tant qu'elle n'est pas délivrée (RG-CON-11)
    public void Annuler()
    {
        if (Statut != StatutOrdonnance.Emise)
            throw new OperationInterditeException("Seule une ordonnance émise peut être annulée.");
        Statut = StatutOrdonnance.Annulee;
        Toucher();
    }

    // Marque l'ordonnance comme délivrée (RG-PHA-07, RG-PHA-10)
    public void MarquerDelivree(Guid pharmacienId)
    {
        if (Statut != StatutOrdonnance.Emise)
            throw new OrdonnanceDejaDelivreeException();
        Statut = StatutOrdonnance.Delivree;
        DelivreeParId = pharmacienId;
        DateDelivrance = DateTime.UtcNow;
        Toucher();
    }
}
