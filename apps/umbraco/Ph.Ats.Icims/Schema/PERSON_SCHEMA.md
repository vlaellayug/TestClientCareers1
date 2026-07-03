# DiDi Person Schema (Sandbox)

`GET /profiledefinitions/v1/person/schema`


```json
{
    "type": "object",
    "properties": {
        "field29360": {
            "type": "string"
        },
        "socialdistributionenabled": {
            "type": "string"
        },
        "portalacceptprivacypolicy": {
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
        "education": {
            "type": "array",
            "items": {
                "type": "object",
                "properties": {
                    "major": {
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
                    "school": {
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
                    "degree": {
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
        },
        "references": {
            "type": "array",
            "items": {
                "type": "object",
                "properties": {
                    "referencescity": {
                        "type": "string"
                    },
                    "referencescompany": {
                        "type": "string"
                    },
                    "referencesstreet1": {
                        "type": "string"
                    },
                    "referencesstate": {
                        "type": "object",
                        "properties": {
                            "id": {
                                "type": "string"
                            },
                            "abbrev": {
                                "type": "string"
                            },
                            "value": {
                                "type": "string"
                            }
                        }
                    },
                    "referencesfirstname": {
                        "type": "string"
                    },
                    "referencesstreet2": {
                        "type": "string"
                    },
                    "referenceszip": {
                        "type": "string"
                    },
                    "referenceslastname": {
                        "type": "string"
                    },
                    "referencescounty": {
                        "type": "string"
                    },
                    "referencesemail": {
                        "type": "string"
                    },
                    "referencescountry": {
                        "type": "object",
                        "properties": {
                            "id": {
                                "type": "string"
                            },
                            "abbrev": {
                                "type": "string"
                            },
                            "value": {
                                "type": "string"
                            }
                        }
                    },
                    "referencesphone": {
                        "type": "string"
                    }
                }
            }
        },
        "hcmiorglevel1": {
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
        "hcmiorglevel2": {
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
        "hcmiorglevel3": {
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
        "hcmiorglevel4": {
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
        "field30227": {
            "type": "string"
        },
        "field29489": {
            "type": "string"
        },
        "field29764": {
            "type": "string"
        },
        "regulatorycountry": {
            "type": "object",
            "properties": {
                "id": {
                    "type": "string"
                },
                "abbrev": {
                    "type": "string"
                },
                "value": {
                    "type": "string"
                }
            }
        },
        "sourceportal": {
            "type": "string"
        },
        "field29760": {
            "type": "string"
        },
        "portaleuresident": {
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
        "field29761": {
            "type": "string"
        },
        "field29520": {
            "type": "string"
        },
        "field29762": {
            "type": "string"
        },
        "field29763": {
            "type": "string"
        },
        "field29492": {
            "type": "string"
        },
        "portalgdprconsenttype": {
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
        "federalmultiplejobs": {
            "type": "string"
        },
        "field29490": {
            "type": "string"
        },
        "field29491": {
            "type": "string"
        },
        "field14653": {
            "type": "string"
        },
        "lastname": {
            "type": "string"
        },
        "tags": {
            "type": "array",
            "items": {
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
        "enddate": {
            "format": "date",
            "type": "string"
        },
        "nationality": {
            "type": "string"
        },
        "gender": {
            "type": "string"
        },
        "restrictprocessingnotified": {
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
        "field30447": {
            "type": "string"
        },
        "field30448": {
            "type": "string"
        },
        "field29346": {
            "type": "string"
        },
        "socialaccounturl": {
            "type": "string"
        },
        "field29463": {
            "type": "string"
        },
        "field29464": {
            "type": "string"
        },
        "email": {
            "type": "string"
        },
        "field29345": {
            "type": "string"
        },
        "externalsource": {
            "type": "string"
        },
        "jobtitle": {
            "type": "string"
        },
        "hcmworkcountry": {
            "type": "string"
        },
        "religion": {
            "type": "string"
        },
        "field29519": {
            "type": "string"
        },
        "hcmipayclass": {
            "type": "string"
        },
        "field29517": {
            "type": "string"
        },
        "field29518": {
            "type": "string"
        },
        "field28387": {
            "type": "string"
        },
        "field29353": {
            "type": "string"
        },
        "field28424": {
            "media": {
                "type": "application/*",
                "binaryEncoding": "base64"
            },
            "type": "string"
        },
        "field28423": {
            "media": {
                "type": "application/*",
                "binaryEncoding": "base64"
            },
            "type": "string"
        },
        "field30273": {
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
        "addresses": {
            "type": "array",
            "items": {
                "type": "object",
                "properties": {
                    "addresscity": {
                        "type": "string"
                    },
                    "addresszip": {
                        "type": "string"
                    },
                    "addresscounty": {
                        "type": "string"
                    },
                    "addressstate": {
                        "type": "object",
                        "properties": {
                            "id": {
                                "type": "string"
                            },
                            "abbrev": {
                                "type": "string"
                            },
                            "value": {
                                "type": "string"
                            }
                        }
                    },
                    "addresstype": {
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
                    "addressstreet2": {
                        "type": "string"
                    },
                    "addressstreet1": {
                        "type": "string"
                    },
                    "primary": {
                        "type": "boolean"
                    }
                }
            }
        },
        "aliases": {
            "type": "array",
            "items": {
                "type": "object",
                "properties": {
                    "aliaseslastname": {
                        "type": "string"
                    },
                    "aliasesdateto": {
                        "format": "date",
                        "type": "string"
                    },
                    "aliasesdatefrom": {
                        "format": "date",
                        "type": "string"
                    },
                    "aliasesfirstname": {
                        "type": "string"
                    }
                }
            }
        },
        "disability": {
            "type": "string"
        },
        "externalid": {
            "type": "string"
        },
        "source": {
            "type": "string"
        },
        "hiredate": {
            "format": "date",
            "type": "string"
        },
        "federaltotaldependentwithholding": {
            "type": "string"
        },
        "field30667": {
            "type": "string"
        },
        "field30668": {
            "type": "string"
        },
        "field29562": {
            "type": "string"
        },
        "hcmipositionid": {
            "type": "string"
        },
        "field29450": {
            "type": "string"
        },
        "field30446": {
            "type": "string"
        },
        "hcmidepartment": {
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
        "integrationpassword": {
            "type": "string"
        },
        "field30836": {
            "type": "string"
        },
        "addresshistory": {
            "type": "array",
            "items": {
                "type": "object",
                "properties": {
                    "addresshistorycity": {
                        "type": "string"
                    },
                    "addresshistorystreet": {
                        "type": "string"
                    },
                    "addresshistoryzip": {
                        "type": "string"
                    },
                    "addresshistorydateto": {
                        "format": "date",
                        "type": "string"
                    },
                    "addresshistorycountry": {
                        "type": "object",
                        "properties": {
                            "id": {
                                "type": "string"
                            },
                            "abbrev": {
                                "type": "string"
                            },
                            "value": {
                                "type": "string"
                            }
                        }
                    },
                    "addresshistorystate": {
                        "type": "object",
                        "properties": {
                            "id": {
                                "type": "string"
                            },
                            "abbrev": {
                                "type": "string"
                            },
                            "value": {
                                "type": "string"
                            }
                        }
                    },
                    "addresshistorydatefrom": {
                        "format": "date",
                        "type": "string"
                    }
                }
            }
        },
        "veteran": {
            "type": "string"
        },
        "formerlastname": {
            "type": "string"
        },
        "hcmiworklocation": {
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
        "workexperience": {
            "type": "array",
            "items": {
                "type": "object",
                "properties": {
                    "workenddate": {
                        "format": "date",
                        "type": "string"
                    },
                    "workcountry": {
                        "type": "object",
                        "properties": {
                            "id": {
                                "type": "string"
                            },
                            "abbrev": {
                                "type": "string"
                            },
                            "value": {
                                "type": "string"
                            }
                        }
                    },
                    "workemployer": {
                        "type": "string"
                    },
                    "worktitle": {
                        "type": "string"
                    },
                    "workcity": {
                        "type": "string"
                    },
                    "workaddress": {
                        "type": "string"
                    },
                    "workzip": {
                        "type": "string"
                    },
                    "workstate": {
                        "type": "object",
                        "properties": {
                            "id": {
                                "type": "string"
                            },
                            "abbrev": {
                                "type": "string"
                            },
                            "value": {
                                "type": "string"
                            }
                        }
                    },
                    "workstartdate": {
                        "format": "date",
                        "type": "string"
                    }
                }
            }
        },
        "field29331": {
            "type": "string"
        },
        "field29332": {
            "type": "string"
        },
        "supervisor": {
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
        "firstname": {
            "type": "string"
        },
        "hcmipaytype": {
            "type": "string"
        },
        "origin": {
            "type": "string"
        },
        "phones": {
            "type": "array",
            "items": {
                "type": "object",
                "properties": {
                    "phonetype": {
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
                    "phonenumber": {
                        "type": "string"
                    },
                    "primary": {
                        "type": "boolean"
                    }
                }
            }
        },
        "groupinformation": {
            "type": "array",
            "items": {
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
        },
        "integrationusername": {
            "type": "string"
        },
        "portalacceptgdpr": {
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
        "field24650": {
            "type": "string"
        },
        "field29387": {
            "type": "string"
        },
        "field29388": {
            "type": "string"
        },
        "field29389": {
            "type": "string"
        },
        "race": {
            "type": "string"
        },
        "field14636": {
            "type": "string"
        },
        "field30665": {
            "type": "string"
        },
        "middlename": {
            "type": "string"
        },
        "field30666": {
            "type": "string"
        },
        "sourcename": {
            "type": "string"
        },
        "field30664": {
            "type": "string"
        },
        "licensecertification": {
            "type": "array",
            "items": {
                "type": "object",
                "properties": {
                    "licensenumber": {
                        "type": "string"
                    },
                    "licensetype": {
                        "type": "string"
                    },
                    "stateissued": {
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
                    "licensecertstatus": {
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
        },
        "federalotherincome": {
            "type": "string"
        },
        "logingroup": {
            "type": "object",
            "properties": {
                "id": {
                    "type": "string"
                },
                "abbrev": {
                    "type": "string"
                },
                "value": {
                    "type": "string"
                }
            }
        },
        "portalgdprconsentduration": {
            "type": "integer"
        },
        "field19481": {
            "type": "string"
        },
        "federaldeductions": {
            "type": "string"
        },
        "sourcechannel": {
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
        "age": {
            "type": "string"
        }
    }
}
```