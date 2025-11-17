# Quick Start Guide - RapidPay API

This guide will walk you through testing all the features of the RapidPay API.

## Prerequisites

- .NET 8.0 SDK installed
- curl or Postman for API testing
- Optional: Visual Studio 2022 or VS Code

## Step 1: Run the Application

### Using .NET CLI:
```bash
cd src/RapidPay.Api
dotnet restore
dotnet run
```

### Using Visual Studio:
1. Open `RapidPay.sln`
2. Press F5 to run
3. Swagger UI opens automatically at `https://localhost:5001`

## Step 2: Authentication

### Login with Default User
```bash
curl -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "username": "admin",
    "password": "admin123"
  }' \
  -k
```

**Response:**
```json
{
  "success": true,
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "username": "admin",
    "expiresAt": "2024-01-01T13:00:00Z"
  },
  "message": "Authentication successful"
}
```

**Save the token** - you'll need it for all subsequent requests!

### Register a New User (Optional)
```bash
curl -X POST https://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "username": "testuser",
    "password": "testpass123"
  }' \
  -k
```

## Step 3: Create a Card

Replace `YOUR_TOKEN` with the token from Step 2.

```bash
curl -X POST https://localhost:5001/api/cards \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "cardNumber": "123456789012345",
    "initialBalance": 1000.00
  }' \
  -k
```

**Response:**
```json
{
  "success": true,
  "data": {
    "id": 1,
    "cardNumber": "123456789012345",
    "balance": 1000.00,
    "createdAt": "2024-01-01T12:00:00Z"
  },
  "message": "Card created successfully"
}
```

### Card Number Rules:
- Must be exactly **15 digits**
- Must be numeric only
- Must be unique

## Step 4: Check Current Fee

Before making a payment, let's check the current UFE fee:

```bash
curl -X GET https://localhost:5001/api/fees/current \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -k
```

**Response:**
```json
{
  "success": true,
  "data": {
    "currentFee": 1.2534,
    "lastUpdated": "2024-01-01T12:00:00Z",
    "nextUpdate": "2024-01-01T13:00:00Z"
  },
  "message": "Current fee retrieved successfully"
}
```

## Step 5: Make a Payment

```bash
curl -X POST https://localhost:5001/api/cards/pay \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "cardNumber": "123456789012345",
    "amount": 50.00
  }' \
  -k
```

**Response:**
```json
{
  "success": true,
  "data": {
    "transactionId": 1,
    "amount": 50.00,
    "fee": 1.25,
    "totalCharge": 51.25,
    "balanceAfter": 948.75,
    "transactionDate": "2024-01-01T12:30:00Z",
    "message": "Payment processed successfully"
  },
  "message": "Payment processed successfully"
}
```

**Note:** The fee is automatically applied from UFE!

## Step 6: Check Balance

```bash
curl -X GET https://localhost:5001/api/cards/123456789012345/balance \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -k
```

**Response:**
```json
{
  "success": true,
  "data": {
    "cardNumber": "123456789012345",
    "balance": 948.75,
    "retrievedAt": "2024-01-01T12:31:00Z"
  },
  "message": "Balance retrieved successfully"
}
```

## Step 7: View Card Details with Transaction History

```bash
curl -X GET https://localhost:5001/api/cards/123456789012345/details \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -k
```

**Response:**
```json
{
  "success": true,
  "data": {
    "id": 1,
    "cardNumber": "123456789012345",
    "balance": 948.75,
    "createdAt": "2024-01-01T12:00:00Z",
    "updatedAt": "2024-01-01T12:30:00Z",
    "recentTransactions": [
      {
        "id": 1,
        "amount": 50.00,
        "fee": 1.25,
        "totalCharge": 51.25,
        "balanceAfter": 948.75,
        "transactionDate": "2024-01-01T12:30:00Z"
      }
    ]
  },
  "message": "Card details retrieved successfully"
}
```

## Step 8: View Fee History

```bash
curl -X GET https://localhost:5001/api/fees/history \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -k
```

**Response:**
```json
{
  "success": true,
  "data": [
    {
      "fee": 1.0000,
      "timestamp": "2024-01-01T11:00:00Z"
    },
    {
      "fee": 1.2534,
      "timestamp": "2024-01-01T12:00:00Z"
    }
  ],
  "message": "Fee history retrieved successfully"
}
```

## Step 9: Force Fee Update (Testing)

For testing purposes, you can force the UFE to update its fee:

```bash
curl -X POST https://localhost:5001/api/fees/force-update \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -k
```

**Response:**
```json
{
  "success": true,
  "data": {
    "currentFee": 0.8421,
    "lastUpdated": "2024-01-01T12:35:00Z",
    "nextUpdate": "2024-01-01T13:35:00Z"
  },
  "message": "Fee updated successfully"
}
```

## Testing Scenarios

### Scenario 1: Insufficient Balance
```bash
curl -X POST https://localhost:5001/api/cards/pay \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "cardNumber": "123456789012345",
    "amount": 10000.00
  }' \
  -k
```

**Expected Response:**
```json
{
  "success": false,
  "message": "Insufficient balance. Required: $10001.25, Available: $948.75"
}
```

### Scenario 2: Invalid Card Number
```bash
curl -X POST https://localhost:5001/api/cards \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "cardNumber": "12345",
    "initialBalance": 100
  }' \
  -k
```

**Expected Response:**
```json
{
  "success": false,
  "message": "Card number must be exactly 15 digits"
}
```

### Scenario 3: Duplicate Card
Try creating the same card number again:
```bash
curl -X POST https://localhost:5001/api/cards \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "cardNumber": "123456789012345",
    "initialBalance": 500
  }' \
  -k
```

**Expected Response:**
```json
{
  "success": false,
  "message": "Card number already exists"
}
```

### Scenario 4: Unauthorized Access
Try accessing without token:
```bash
curl -X GET https://localhost:5001/api/cards/123456789012345/balance \
  -k
```

**Expected Response:**
```
401 Unauthorized
```

## Using Swagger UI

If you prefer a graphical interface:

1. Navigate to `https://localhost:5001` in your browser
2. Click **"Authorize"** button at the top
3. Login to get a token (use `/api/auth/login`)
4. Copy the token from the response
5. Click **"Authorize"** again and enter: `Bearer YOUR_TOKEN`
6. Now you can test all endpoints directly from the UI!

## Testing Concurrency

### Multiple Payments on Same Card
Open multiple terminals and run payments simultaneously:

**Terminal 1:**
```bash
curl -X POST https://localhost:5001/api/cards/pay \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"cardNumber": "123456789012345", "amount": 10}' \
  -k
```

**Terminal 2:**
```bash
curl -X POST https://localhost:5001/api/cards/pay \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"cardNumber": "123456789012345", "amount": 20}' \
  -k
```

**Result:** Both payments process correctly without race conditions! ✓

### Automated Load Test
Run the provided test script:
```bash
chmod +x test-api.sh
./test-api.sh
```

This will:
- Create 5 test cards
- Make 10 concurrent payments on one card
- Verify balance consistency
- Test fee updates
- Perform 50 concurrent balance checks

## Common Issues

### Issue: "dotnet: command not found"
**Solution:** Install .NET 8.0 SDK from https://dot.net/download

### Issue: "Port 5001 already in use"
**Solution:** Change the port in `Properties/launchSettings.json`

### Issue: "Certificate not trusted"
**Solution:** Use `-k` flag with curl, or trust the dev certificate:
```bash
dotnet dev-certs https --trust
```

### Issue: "Token expired"
**Solution:** Login again to get a new token (tokens expire after 60 minutes)

Happy testing! 🚀
