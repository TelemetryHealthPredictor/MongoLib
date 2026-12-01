namespace MongoLib.Documents
{
    public enum FlightSource
    {
        // Written from the live topic (telemetry-topic)
        Live,

        // Written from an uploaded Pcap (telemetry-import)
        Import
    }
}
