package com.v2ray.ang.service

import org.junit.jupiter.api.Assertions.*
import org.junit.jupiter.api.Test

class TestRequestOwnershipTest {
    @Test fun cancellingOneNormalTestPreservesOtherRequests() {
        assertTrue(matchesTestRequest("current", "current"))
        assertFalse(matchesTestRequest("current", "another-owner"))
        assertFalse(matchesTestRequest("old-request", "new-request"))
    }

    @Test fun legacyGlobalCancelStillMatchesEveryWorker() {
        assertTrue(matchesTestRequest("", "first"))
        assertTrue(matchesTestRequest("", "second"))
    }
}
