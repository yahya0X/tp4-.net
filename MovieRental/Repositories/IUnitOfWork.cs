namespace MovieRental.Repositories
{
    public interface IUnitOfWork
    {
        Task SaveChangesAsync();
    }

    public interface ICatalogUnitOfWork : IUnitOfWork { }

    public interface IRentalUnitOfWork : IUnitOfWork { }
}
