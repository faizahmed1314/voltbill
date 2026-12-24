-- Lecture 12.5: fill billingdb with 2,000,000 old bills so a slow query shows up.
-- Run it in pgAdmin, or with psql against the billingdb database.
INSERT INTO "Bills" ("Id", "CustomerId", "CustomerEmail", "Period", "Status", "UsageKwh",
                     "Total_Amount", "Total_Currency", "Lines", "IssuedAt", "PaidAt")
SELECT gen_random_uuid(),
       gen_random_uuid(),
       'demo' || n || '@example.com',
       to_char(DATE '1900-01-01' + (n % 12000) * INTERVAL '1 month', 'YYYY-MM'),
       'Paid',
       200,
       33.00,
       'USD',
       '[]',
       now(),
       now()
FROM generate_series(1, 2000000) AS n;

ANALYZE "Bills";
