
-- Works when psql is installed on local machine
-- to run script use -> psql -U AdminGeorgia -h localhost -d GateWay -f Seed.sql
-- when prompted for password, enter -> SolenSkinner

-- Adds the connection strings to the user secrets for the application
--dotnet user-secrets set "ConnectionStrings:CustomerLogin" "User ID=CustomerLoginAdmin;Password=LoginSolenSkinner;Host=localhost;Port=5432;Database=CustomerLogin;"
--dotnet user-secrets set "ConnectionStrings:CustomerInfo" "User ID=CustomerInfoAdmin;Password=DetailsSolenSkinner;Host=localhost;Port=5432;Database=CustomerInfo;"
--dotnet user-secrets set "JwtSettings:Secret" "GC]i6O]qoBCzt[DnA<wpI6].;$v%w{(hQ6j>cv/&pKr"


-- Creates a user with login and password
CREATE ROLE "CustomerLoginAdmin" WITH LOGIN PASSWORD 'LoginSolenSkinner';

-- Creates a database with the user as owner
CREATE DATABASE "CustomerLogin"
    OWNER "CustomerLoginAdmin"
    ENCODING 'UTF8'
    TEMPLATE template0;

-- Connects to the newly created database
\c "CustomerLogin"

-- Creates a table for user login information
CREATE TABLE "CustomerAccess" (
    Id UUID PRIMARY KEY DEFAULT uuidv7(),
    Email VARCHAR(50) NOT NULL UNIQUE,
    Password VARCHAR(100) NOT NULL,
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

INSERT INTO "CustomerAccess" (Email, Password) VALUES
('john@foo.com', '75K3eLr+dx6JJFuJ7LwIpEpOFmwGZZkRiB84PURz6U8='), --password123
('jane@bar.com', '75K3eLr+dx6JJFuJ7LwIpEpOFmwGZZkRiB84PURz6U8='), --password123
('bob@baz.com', '75K3eLr+dx6JJFuJ7LwIpEpOFmwGZZkRiB84PURz6U8='); --password123


-- Gives user all privileges on the database and the table
GRANT ALL PRIVILEGES ON DATABASE "CustomerLogin" TO "CustomerLoginAdmin";
GRANT ALL PRIVILEGES ON "CustomerAccess" TO "CustomerLoginAdmin";

-- Prevents other users from connecting to the database
REVOKE CONNECT ON DATABASE "CustomerLogin" FROM PUBLIC;
GRANT CONNECT ON DATABASE "CustomerLogin" TO "CustomerLoginAdmin";


-- Creates a user with login and password
CREATE ROLE "CustomerInfoAdmin" WITH LOGIN PASSWORD 'DetailsSolenSkinner';

-- Creates a database with the user as owner
CREATE DATABASE "CustomerInfo"
    OWNER "CustomerInfoAdmin"
    ENCODING 'UTF8'
    TEMPLATE template0;

\c "CustomerInfo"

CREATE TABLE "CustomerDetails" (
    Id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    UserId UUID NOT NULL,
    FirstName VARCHAR(50) NOT NULL,
    LastName VARCHAR(50) NOT NULL,
    Address VARCHAR(100) NOT NULL,
    PostalCode VARCHAR(10) NOT NULL,
    City VARCHAR(50) NOT NULL,
    State VARCHAR(50) NOT NULL,
    Country VARCHAR(50) NOT NULL,
    PhoneNumber VARCHAR(15) NOT NULL,
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);


-- Gives user all privileges on the database and the table
GRANT ALL PRIVILEGES ON DATABASE "CustomerInfo" TO "CustomerInfoAdmin";
GRANT ALL PRIVILEGES ON "CustomerDetails" TO "CustomerInfoAdmin";

-- Prevents other users from connecting to the database
REVOKE CONNECT ON DATABASE "CustomerInfo" FROM PUBLIC;
GRANT CONNECT ON DATABASE "CustomerInfo" TO "CustomerInfoAdmin";


-- ==========================================
-- Warehouse Service Database
-- ==========================================

-- Create a dedicated database user for Warehouse Service.
CREATE ROLE warehouse_admin
    WITH LOGIN PASSWORD 'WarehouseDevPassword';

-- Create a database owned by Warehouse Service.
CREATE DATABASE warehouse
    OWNER warehouse_admin
    ENCODING 'UTF8'
    TEMPLATE template0;

-- Prevent unauthorized database connections.
REVOKE CONNECT ON DATABASE warehouse FROM PUBLIC;

GRANT CONNECT ON DATABASE warehouse TO warehouse_admin;

-- Connect to the Warehouse database.
\c warehouse

-- Ensure that Warehouse owns its database objects.
SET ROLE warehouse_admin;


-- ==========================================
-- EF Core Initial Migration
-- ==========================================

CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory"
        PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

CREATE TABLE inventory_items (
    id uuid NOT NULL,
    product_id uuid NOT NULL,
    book_id uuid NOT NULL,
    seller_id uuid NOT NULL,
    available_quantity integer NOT NULL,
    CONSTRAINT pk_inventory_items PRIMARY KEY (id),
    CONSTRAINT ck_inventory_available_quantity
        CHECK (available_quantity >= 0)
);

CREATE TABLE stock_reservations (
    id uuid NOT NULL,
    order_id uuid NOT NULL,
    status integer NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_stock_reservations PRIMARY KEY (id),
    CONSTRAINT ck_reservation_status
        CHECK (status IN (1, 2, 3, 4))
);

CREATE TABLE stock_reservation_items (
    id uuid NOT NULL,
    reservation_id uuid NOT NULL,
    inventory_item_id uuid,
    product_id uuid NOT NULL,
    line_number integer NOT NULL,
    requested_quantity integer NOT NULL,
    reserved_quantity integer NOT NULL,

    CONSTRAINT pk_stock_reservation_items
        PRIMARY KEY (id),

    CONSTRAINT ck_reservation_item_inventory_required
        CHECK (
            inventory_item_id IS NOT NULL
            OR reserved_quantity = 0
        ),

    CONSTRAINT ck_reservation_item_line_number
        CHECK (line_number > 0),

    CONSTRAINT ck_reservation_item_requested_quantity
        CHECK (requested_quantity > 0),

    CONSTRAINT ck_reservation_item_reserved_quantity
        CHECK (
            reserved_quantity >= 0
            AND reserved_quantity <= requested_quantity
        ),

    CONSTRAINT fk_reservation_item_inventory
        FOREIGN KEY (inventory_item_id)
        REFERENCES inventory_items (id)
        ON DELETE RESTRICT,

    CONSTRAINT fk_reservation_item_reservation
        FOREIGN KEY (reservation_id)
        REFERENCES stock_reservations (id)
        ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ux_inventory_book_seller
    ON inventory_items (book_id, seller_id);

CREATE UNIQUE INDEX ux_inventory_product_id
    ON inventory_items (product_id);

CREATE INDEX ix_reservation_item_inventory_id
    ON stock_reservation_items (inventory_item_id);

CREATE UNIQUE INDEX ux_reservation_item_line
    ON stock_reservation_items (reservation_id, line_number);

CREATE UNIQUE INDEX ux_reservation_order_id
    ON stock_reservations (order_id);

-- Register the applied migration in EF Core.
INSERT INTO "__EFMigrationsHistory"
    ("MigrationId", "ProductVersion")
VALUES
    ('20261203174838_InitialWarehouseSchema', '10.0.15');

COMMIT;

-- Restore the original database role.
RESET ROLE;
