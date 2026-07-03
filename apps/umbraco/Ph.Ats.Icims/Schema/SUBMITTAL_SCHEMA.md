# DiDi Submittal Schema (Sandbox)

`GET /profiledefinitions/v1/submittal/schema`

```json
{
    "type": "object",
    "properties": {
        "field30096": {
            "type": "string"
        },
        "field30075": {
            "type": "string"
        },
        "field30093": {
            "type": "string"
        },
        "field30090": {
            "type": "string"
        },
        "source": {
            "type": "string"
        },
        "field30114": {
            "type": "string"
        },
        "field30078": {
            "type": "string"
        },
        "field30111": {
            "type": "string"
        },
        "sourceorigin": {
            "type": "object",
            "properties": {
                "id": {
                    "type": "string"
                },
                "formattedvalue": {
                    "type": "string"
                },
                "value": {
                    "type": "string"
                }
            }
        },
        "field30099": {
            "type": "string"
        },
        "field30108": {
            "type": "string"
        },
        "portal": {
            "type": "string"
        },
        "placementfeepercentage": {
            "type": "number"
        },
        "field30084": {
            "type": "string"
        },
        "sourceemail": {
            "type": "string"
        },
        "sourcedevice": {
            "type": "string"
        },
        "field30081": {
            "type": "string"
        },
        "field30105": {
            "type": "string"
        },
        "sourcename": {
            "type": "string"
        },
        "field30102": {
            "type": "string"
        },
        "sourcephone": {
            "type": "string"
        },
        "field30087": {
            "type": "string"
        },
        "fixedplacementfee": {
            "type": "object",
            "properties": {
                "amountstring": {
                    "type": "string"
                },
                "amount": {
                    "type": "number"
                },
                "currency": {
                    "type": "string"
                }
            }
        },
        "field30117": {
            "type": "string"
        },
        "mobilehiringmanagerreviewreason": {
            "type": "object",
            "properties": {
                "id": {
                    "type": "string"
                },
                "formattedvalue": {
                    "type": "string"
                },
                "value": {
                    "type": "string"
                }
            }
        },
        "associatedprofile": {
            "type": "object",
            "properties": {
                "profile": {
                    "type": "string"
                },
                "id": {
                    "type": "integer"
                },
                "value": {
                    "type": "string"
                }
            }
        },
        "baseprofile": {
            "type": "object",
            "properties": {
                "profile": {
                    "type": "string"
                },
                "id": {
                    "type": "integer"
                },
                "value": {
                    "type": "string"
                }
            }
        },
        "sourcechannel": {
            "type": "string"
        },
        "sourceexternalid": {
            "type": "string"
        },
        "sourceperson": {
            "type": "object",
            "properties": {
                "profile": {
                    "type": "string"
                },
                "id": {
                    "type": "integer"
                },
                "value": {
                    "type": "string"
                }
            }
        },
        "field29971": {
            "type": "object",
            "properties": {
                "profile": {
                    "type": "string"
                },
                "id": {
                    "type": "integer"
                },
                "value": {
                    "type": "string"
                }
            }
        },
        "status": {
            "type": "object",
            "properties": {
                "id": {
                    "type": "string"
                },
                "formattedvalue": {
                    "type": "string"
                },
                "value": {
                    "type": "string"
                }
            }
        }
    }
}
```