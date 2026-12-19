-- OrderDesk schema for SQLite.
-- Money is stored in dollars. Rates are fractions: 0.05 means 5%.

CREATE TABLE customers (
    customer_id   INTEGER PRIMARY KEY,
    name          TEXT    NOT NULL,
    email         TEXT    NOT NULL,
    state         TEXT    NOT NULL CHECK (length(state) = 2),
    discount_rate NUMERIC NOT NULL DEFAULT 0 CHECK (discount_rate BETWEEN 0 AND 0.5)
);

CREATE TABLE products (
    product_id INTEGER PRIMARY KEY,
    sku        TEXT    NOT NULL UNIQUE,
    name       TEXT    NOT NULL,
    unit_price NUMERIC NOT NULL CHECK (unit_price > 0)
);

CREATE TABLE orders (
    order_id    INTEGER PRIMARY KEY,
    customer_id INTEGER NOT NULL REFERENCES customers (customer_id),
    order_date  TEXT    NOT NULL, -- yyyy-mm-dd
    status      TEXT    NOT NULL DEFAULT 'Open'
                CHECK (status IN ('Open', 'Shipped', 'Cancelled'))
);

CREATE TABLE order_lines (
    order_id   INTEGER NOT NULL REFERENCES orders (order_id),
    line_no    INTEGER NOT NULL,
    product_id INTEGER NOT NULL REFERENCES products (product_id),
    quantity   INTEGER NOT NULL CHECK (quantity > 0),
    unit_price NUMERIC NOT NULL, -- the product's price when the order was placed
    PRIMARY KEY (order_id, line_no)
);

CREATE INDEX ix_orders_customer ON orders (customer_id);
CREATE INDEX ix_orders_date ON orders (order_date);
