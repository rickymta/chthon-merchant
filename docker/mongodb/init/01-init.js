// MongoDB initialization script for Chthon Payment Gateway Read Database

// Switch to the read database
use chthon_payment_gateway_read;

// Create application user
db.createUser({
  user: "chthon_read",
  pwd: "ChthonRead2024!",
  roles: [
    { role: "readWrite", db: "chthon_payment_gateway_read" }
  ]
});

// Create collections with validation schemas
// These collections will store denormalized read models

// Merchants Read Model
db.createCollection("merchants", {
  validator: {
    $jsonSchema: {
      bsonType: "object",
      required: ["_id", "merchantId", "businessName", "status", "createdAt"],
      properties: {
        _id: { bsonType: "objectId" },
        merchantId: { bsonType: "string" },
        businessName: { bsonType: "string" },
        status: { bsonType: "string" },
        createdAt: { bsonType: "date" },
        updatedAt: { bsonType: "date" }
      }
    }
  }
});

// Orders Read Model
db.createCollection("orders", {
  validator: {
    $jsonSchema: {
      bsonType: "object",
      required: ["_id", "orderId", "merchantId", "status", "totalAmount", "createdAt"],
      properties: {
        _id: { bsonType: "objectId" },
        orderId: { bsonType: "string" },
        merchantId: { bsonType: "string" },
        status: { bsonType: "string" },
        totalAmount: { bsonType: "object" },
        createdAt: { bsonType: "date" },
        updatedAt: { bsonType: "date" }
      }
    }
  }
});

// Payments Read Model
db.createCollection("payments", {
  validator: {
    $jsonSchema: {
      bsonType: "object",
      required: ["_id", "paymentId", "merchantId", "status", "amount", "createdAt"],
      properties: {
        _id: { bsonType: "objectId" },
        paymentId: { bsonType: "string" },
        merchantId: { bsonType: "string" },
        status: { bsonType: "string" },
        amount: { bsonType: "object" },
        createdAt: { bsonType: "date" },
        updatedAt: { bsonType: "date" }
      }
    }
  }
});

// Create indexes for optimal query performance
// Merchant indexes
db.merchants.createIndex({ merchantId: 1 }, { unique: true });
db.merchants.createIndex({ businessName: 1 });
db.merchants.createIndex({ status: 1 });
db.merchants.createIndex({ createdAt: -1 });
db.merchants.createIndex({ "riskProfile.level": 1 });

// Order indexes
db.orders.createIndex({ orderId: 1 }, { unique: true });
db.orders.createIndex({ merchantId: 1 });
db.orders.createIndex({ status: 1 });
db.orders.createIndex({ createdAt: -1 });
db.orders.createIndex({ merchantId: 1, status: 1 });
db.orders.createIndex({ merchantId: 1, createdAt: -1 });
db.orders.createIndex({ "totalAmount.amount": 1 });

// Payment indexes
db.payments.createIndex({ paymentId: 1 }, { unique: true });
db.payments.createIndex({ merchantId: 1 });
db.payments.createIndex({ status: 1 });
db.payments.createIndex({ createdAt: -1 });
db.payments.createIndex({ merchantId: 1, status: 1 });
db.payments.createIndex({ merchantId: 1, createdAt: -1 });
db.payments.createIndex({ "amount.amount": 1 });

// Insert test data
db.merchants.insertOne({
  merchantId: "MERCHANT_001",
  businessName: "Test Merchant",
  status: "Active",
  createdAt: new Date(),
  updatedAt: new Date()
});

print("MongoDB Read Database initialized successfully");
print("Database: " + db.getName());
print("Collections created with indexes for optimal performance");
