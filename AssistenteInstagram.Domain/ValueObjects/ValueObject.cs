using System.Collections.Generic;

namespace AssistenteInstagram.Domain.ValueObjects;

public abstract class ValueObject
{
    protected abstract IEnumerable<object?> GetEqualityComponents();

    public override bool Equals(object? obj)
    {
        if (obj is not ValueObject other)
        {
            return false;
        }

        using var thisComponents = GetEqualityComponents().GetEnumerator();
        using var otherComponents = other.GetEqualityComponents().GetEnumerator();

        while (thisComponents.MoveNext() && otherComponents.MoveNext())
        {
            if (thisComponents.Current is null ^ otherComponents.Current is null)
            {
                return false;
            }

            if (thisComponents.Current is not null && !thisComponents.Current.Equals(otherComponents.Current))
            {
                return false;
            }
        }

        return !thisComponents.MoveNext() && !otherComponents.MoveNext();
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            foreach (var component in GetEqualityComponents())
            {
                hash = hash * 23 + (component?.GetHashCode() ?? 0);
            }
            return hash;
        }
    }
}
