namespace MongoLib
{
    public readonly record struct TelemetrySample(DateTime Timestamp, double Value);
}