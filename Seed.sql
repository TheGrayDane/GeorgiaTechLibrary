-- Works when psql is installed on local machine
-- to run scipt use -> psql -U admin_georgia -h localhost -d gateway -f Seed.sql 
-- when prompted for password, enter -> SolenSkinner

-- Adds the connection strings to the user secrets for the application
--dotnet user-secrets set "ConnectionStrings:CustomerLogin" "User ID=login_admin;Password=LoginSolenSkinner;Host=localhost;Port=5432;Database=customer_login;"
--dotnet user-secrets set "ConnectionStrings:CustomerInfo" "User ID=customer_admin;Password=DetailsSolenSkinner;Host=localhost;Port=5432;Database=customer_info;"
--dotnet user-secrets set "ConnectionStrings:Books" "User ID=book_admin;Password=BookSolenSkinner;Host=localhost;Port=5432;Database=books;"
--dotnet user-secrets set "ConnectionStrings:Orders" "User ID=order_admin;Password=OrderSolenSkinner;Host=localhost;Port=5432;Database=books;"
--dotnet user-secrets set "JwtSettings:Secret" "GC]i6O]qoBCzt[DnA<wpI6].;$v%w{(hQ6j>cv/&pKr"


-- Creates a user with login and password
CREATE ROLE login_admin WITH LOGIN PASSWORD 'LoginSolenSkinner';

-- Creates a database with the user as owner
CREATE DATABASE customer_login
    OWNER login_admin
    ENCODING 'UTF8'
    TEMPLATE template0;

-- Connects to the newly created database
\c customer_login
-- Creates a table for user login information

CREATE TABLE customer_access (
    id UUID PRIMARY KEY DEFAULT uuidv7(), 
    email VARCHAR(50) NOT NULL UNIQUE, 
    password VARCHAR(100) NOT NULL,
    created TIMESTAMP DEFAULT CURRENT_TIMESTAMP
    );

INSERT INTO customer_access (email, password) VALUES 
('john@foo.com', '75K3eLr+dx6JJFuJ7LwIpEpOFmwGZZkRiB84PURz6U8='), --password123
('jane@bar.com', '75K3eLr+dx6JJFuJ7LwIpEpOFmwGZZkRiB84PURz6U8='), --password123
('bob@baz.com', '75K3eLr+dx6JJFuJ7LwIpEpOFmwGZZkRiB84PURz6U8=');  --password123


-- Gives user all privileges on the database and the table
GRANT ALL PRIVILEGES ON DATABASE customer_login TO login_admin;
GRANT ALL PRIVILEGES ON customer_access TO login_admin;

-- Optional: prevents other users from connecting to the database
REVOKE CONNECT ON DATABASE customer_login FROM PUBLIC;
GRANT CONNECT ON DATABASE customer_login TO login_admin;

-- Creates a user with login and password
CREATE ROLE customer_admin WITH LOGIN PASSWORD 'DetailsSolenSkinner';

-- Creates a database with the user as owner
CREATE DATABASE customer_info
    OWNER customer_admin
    ENCODING 'UTF8'
    TEMPLATE template0;

\c customer_info

CREATE TABLE customer_detail (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    userid UUID NOT NULL,
    firstname VARCHAR(50) NOT NULL,
    lastname VARCHAR(50) NOT NULL,
    address VARCHAR(100) NOT NULL,
    postalcode VARCHAR(10) NOT NULL,
    city VARCHAR(50) NOT NULL,
    state VARCHAR(50) NOT NULL,
    country VARCHAR(50) NOT NULL,
    phone VARCHAR(15) NOT NULL,
    created TIMESTAMP DEFAULT CURRENT_TIMESTAMP
    );


-- Gives user all privileges on the database and the table
GRANT ALL PRIVILEGES ON DATABASE customer_info TO customer_admin;
GRANT ALL PRIVILEGES ON customer_detail TO customer_admin;

-- Optional: prevents other users from connecting to the database
REVOKE CONNECT ON DATABASE customer_info FROM PUBLIC;
GRANT CONNECT ON DATABASE customer_info TO customer_admin;


CREATE ROLE book_admin WITH LOGIN PASSWORD 'BookSolenSkinner';
CREATE DATABASE books OWNER book_admin ENCODING 'UTF8' TEMPLATE template0 CONNECTION LIMIT = -1;

\c books

CREATE TABLE author (
    id UUID PRIMARY KEY DEFAULT uuidv7(),
    name VARCHAR(150) NOT NULL UNIQUE
);

CREATE TABLE publisher (
    id UUID PRIMARY KEY DEFAULT uuidv7(),
    name VARCHAR(150) NOT NULL UNIQUE
);

CREATE TABLE category (
    id UUID PRIMARY KEY DEFAULT uuidv7(),
    name VARCHAR(150) NOT NULL UNIQUE
);

CREATE TABLE book (
    id UUID PRIMARY KEY DEFAULT uuidv7(),
    title VARCHAR(150) NOT NULL,
    author UUID,
    CONSTRAINT fk_author
       FOREIGN KEY (author) REFERENCES author (id),
    description VARCHAR(250) NOT NULL,
    publisher UUID,
    CONSTRAINT fk_publisher
       FOREIGN KEY (Publisher) REFERENCES publisher (id),
    price DECIMAL(10, 2) NOT NULL,
    publishmonth VARCHAR(10) NOT NULL,
    publishyear VARCHAR(10) NOT NULL,
    created TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE book_cat_ref (
  book_id UUID,
  CONSTRAINT fk_book
      FOREIGN KEY (book_id) REFERENCES book (id),
  category_id UUID,
  CONSTRAINT fk_category
      FOREIGN KEY (category_id) REFERENCES category (id)
);

-- Gives user all privileges on the database and the table
GRANT ALL PRIVILEGES ON DATABASE books TO book_admin;
GRANT ALL PRIVILEGES ON author TO book_admin;
GRANT ALL PRIVILEGES ON publisher TO book_admin;
GRANT ALL PRIVILEGES ON category TO book_admin;
GRANT ALL PRIVILEGES ON book TO book_admin;
GRANT ALL PRIVILEGES ON book_cat_ref TO book_admin;

-- Optional: prevents other users from connecting to the database
REVOKE CONNECT ON DATABASE books FROM PUBLIC;
GRANT CONNECT ON DATABASE books TO book_admin;

CREATE ROLE order_admin WITH LOGIN PASSWORD 'OrderSolenSkinner';
CREATE DATABASE orders OWNER order_admin ENCODING 'UTF8' TEMPLATE template0 CONNECTION LIMIT = -1;

-- Optional: prevents other users from connecting to the database
REVOKE CONNECT ON DATABASE orders FROM PUBLIC;
GRANT CONNECT ON DATABASE orders TO order_admin;

