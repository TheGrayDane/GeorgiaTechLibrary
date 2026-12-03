-- Works when psql is installed on local machine
-- to run scipt use -> psql -U AdminGeorgia -h localhost -d GateWay -f Seed.sql 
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
('bob@baz.com', '75K3eLr+dx6JJFuJ7LwIpEpOFmwGZZkRiB84PURz6U8=');  --password123


-- Gives user all privileges on the database and the table
GRANT ALL PRIVILEGES ON DATABASE "CustomerLogin" TO "CustomerLoginAdmin";
GRANT ALL PRIVILEGES ON "CustomerAccess" TO "CustomerLoginAdmin";

-- Optional: prevents other users from connecting to the database
REVOKE CONNECT ON DATABASE "CustomerLogin" FROM PUBLIC;
GRANT CONNECT ON DATABASE "CustomerLogin" TO CustomerLoginAdmin;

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

-- Optional: prevents other users from connecting to the database
REVOKE CONNECT ON DATABASE "CustomerInfo" FROM PUBLIC;
GRANT CONNECT ON DATABASE "CustomerInfo" TO CustomerInfoAdmin;
