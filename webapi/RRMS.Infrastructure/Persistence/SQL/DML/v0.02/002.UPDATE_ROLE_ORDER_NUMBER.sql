UPDATE roles
SET order_number = CASE code
    WHEN 'SuperAdmin' THEN 1
    WHEN 'Admin' THEN 2
    WHEN 'Landlord' THEN 3
    WHEN 'Tenant' THEN 4
END
WHERE code IN ('SuperAdmin', 'Admin', 'Landlord', 'Tenant');
