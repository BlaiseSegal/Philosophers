namespace Philosophers.Core;

public interface IRandomProvider
{
    int Next(int minValue, int maxValue);
}
