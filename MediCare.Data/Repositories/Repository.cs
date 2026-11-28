using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories;

// generic repository - basic CRUD for any entity
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id);
    IQueryable<T> Query();
    Task<List<T>> ListAsync(Expression<Func<T, bool>>? filter = null);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}

public class Repository<T> : IRepository<T> where T : class
{
    protected readonly ApplicationDbContext Db;

    public Repository(ApplicationDbContext db)
    {
        Db = db;
    }

    public async Task<T?> GetByIdAsync(int id)
    {
        return await Db.Set<T>().FindAsync(id);
    }

    public IQueryable<T> Query()
    {
        return Db.Set<T>().AsQueryable();
    }

    public async Task<List<T>> ListAsync(Expression<Func<T, bool>>? filter = null)
    {
        if (filter == null) return await Db.Set<T>().ToListAsync();
        return await Db.Set<T>().Where(filter).ToListAsync();
    }

    public async Task AddAsync(T entity)
    {
        await Db.Set<T>().AddAsync(entity);
    }

    public void Update(T entity)
    {
        Db.Set<T>().Update(entity);
    }

    public void Remove(T entity)
    {
        Db.Set<T>().Remove(entity);
    }
}
