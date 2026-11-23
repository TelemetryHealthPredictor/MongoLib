using MongoDB.Bson;
using MongoDB.Driver;
using MongoLib.Documents;
using ParameterDataLib;

namespace MongoLib
{
    internal sealed class TelemetryWriter : ITelemetryWriter
    {
        private const int NewFlightMinutes = 2;

        private readonly MongoContext _context;

        internal TelemetryWriter(MongoContext context)
        {
            _context = context;
        }

        public async Task<string?> WritePacketAsync(ParameterData[] measurements, CancellationToken ct = default)
        {
            if (measurements is null || measurements.Length == 0)
            {
                return null;
            }

            ulong timestampMs = measurements[0].TimestampMS;
            DateTime packetTime = DateTimeOffset.FromUnixTimeMilliseconds((long)timestampMs).UtcDateTime;
            DateTime windowStart = packetTime.AddMinutes(-NewFlightMinutes);

            FilterDefinitionBuilder<FlightDocument> flightFilter = Builders<FlightDocument>.Filter;

            // 1. Check if there is a flight with an EndTime within the 2 minutes before this packet's timestamp
            FilterDefinition<FlightDocument> recentFlightFilter =
                flightFilter.Gte(x => x.EndTime, windowStart) &
                flightFilter.Lte(x => x.EndTime, packetTime);

            FlightDocument? existingFlight = await _context.Flights
                .Find(recentFlightFilter)
                .SortByDescending(x => x.EndTime)
                .FirstOrDefaultAsync(ct);

            string flightId;

            if (existingFlight is not null)
            {
                flightId = existingFlight.Id;

                // Adjust flight's end time to be this timestamp
                await _context.Flights.UpdateOneAsync(
                    flightFilter.Eq(x => x.Id, flightId),
                    Builders<FlightDocument>.Update.Set(x => x.EndTime, packetTime),
                    cancellationToken: ct);
            }
            else
            {
                // 2. Check if the timestamp puts it between the StartTime and EndTime of an existing flight
                FilterDefinition<FlightDocument> betweenFilter =
                    flightFilter.Lte(x => x.StartTime, packetTime) &
                    flightFilter.Gte(x => x.EndTime, packetTime);

                bool isBetweenExistingFlight = await _context.Flights
                    .Find(betweenFilter)
                    .AnyAsync(ct);

                if (isBetweenExistingFlight)
                {
                    // Ignore packet and do not write anything
                    return null;
                }

                // 3. Create a new flight setting both StartTime and EndTime to the timestamp
                FlightDocument newFlight = new FlightDocument
                {
                    StartTime = packetTime,
                    EndTime = packetTime
                };

                await _context.Flights.InsertOneAsync(newFlight, cancellationToken: ct);
                flightId = newFlight.Id;
            }

            // Write the packet belonging to the resolved flight
            string[] fields = new string[measurements.Length];
            double[] values = new double[measurements.Length];

            for (int i = 0; i < measurements.Length; i++)
            {
                fields[i] = measurements[i].Name;
                values[i] = measurements[i].Value;
            }

            TelemetryPacketDocument packet = new TelemetryPacketDocument
            {
                FlightId = flightId,
                Timestamp = packetTime,
                Fields = fields,
                Values = values
            };

            await _context.TelemetryPackets.InsertOneAsync(packet, cancellationToken: ct);

            return flightId;
        }

        public async Task WritePacketsAsync(string flightID, IEnumerable<ParameterData[]> packets, CancellationToken ct = default)
        {
            List<TelemetryPacketDocument> documents = [];
            DateTime latestTimestamp = DateTime.MinValue;

            foreach (ParameterData[] packet in packets)
            {
                ulong timestampMs = packet[0].TimestampMS;
                DateTime timestamp = DateTimeOffset.FromUnixTimeMilliseconds((long)timestampMs).UtcDateTime;

                if (timestamp > latestTimestamp)
                {
                    latestTimestamp = timestamp;
                }

                string[] fields = new string[packet.Length];
                double[] values = new double[packet.Length];

                for (int i = 0; i < packet.Length; i++)
                {
                    fields[i] = packet[i].Name;
                    values[i] = packet[i].Value;
                }

                documents.Add(new TelemetryPacketDocument
                {
                    FlightId = flightID,
                    Timestamp = timestamp,
                    Fields = fields,
                    Values = values
                });
            }

            if (documents.Count == 0)
            {
                return;
            }

            await _context.TelemetryPackets.InsertManyAsync(documents, cancellationToken: ct);

            // Move the flight's EndTime forward to the timestamp of the newest packet written
            await _context.Flights.UpdateOneAsync(
                Builders<FlightDocument>.Filter.Eq(x => x.Id, flightID),
                Builders<FlightDocument>.Update.Max(x => x.EndTime, latestTimestamp),
                cancellationToken: ct);
        }
    }
}