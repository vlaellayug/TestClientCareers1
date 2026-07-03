# DiDi Source Schema (Sandbox)

`GET /profiledefinitions/v1/source/schema`

```json
{
    "type": "object",
    "properties": {
        "owner": {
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
        "overview": {
            "type": "string"
        },
        "folder": {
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
        "title": {
            "type": "string"
        }
    }
}
```