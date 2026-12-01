using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Interface;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id);
    IQueryable<T> Query();
    Task<List<T>> ListAsync(Expression<Func<T, bool>>? filter = null);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
