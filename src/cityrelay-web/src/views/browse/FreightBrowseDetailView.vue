<template>
  <div class="page-container">
    <div v-if="loading" class="page-card empty-tip">加载中…</div>

    <template v-else-if="freight">
      <div class="page-card">
        <div class="page-header">
          <h3>货源详情</h3>
          <el-space>
            <el-button @click="router.push('/browse')">返回列表</el-button>
          </el-space>
        </div>

        <el-descriptions :column="3" border>
          <el-descriptions-item label="货源编号">{{ freight.freightNo }}</el-descriptions-item>
          <el-descriptions-item label="货源标题" :span="2">{{ freight.freightTitle }}</el-descriptions-item>
          <el-descriptions-item label="货物名称">{{ freight.cargoName }}</el-descriptions-item>
          <el-descriptions-item label="货物描述" :span="2">
            {{ freight.cargoDescription || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="重量">
            {{ freight.weight !== null ? `${freight.weight} ${unitLabel(WeightUnitOptions, freight.weightUnit)}` : '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="体积">
            {{ freight.volume !== null ? `${freight.volume} ${unitLabel(VolumeUnitOptions, freight.volumeUnit)}` : '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="数量">
            {{ freight.quantity !== null ? `${freight.quantity} ${unitLabel(QuantityUnitOptions, freight.quantityUnit)}` : '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="起点">
            {{ freight.originProvinceCode }} / {{ freight.originCityCode }}
            {{ freight.originDistrictCode ? `/ ${freight.originDistrictCode}` : '' }}
          </el-descriptions-item>
          <el-descriptions-item label="终点" :span="2">
            {{ freight.destinationProvinceCode }} / {{ freight.destinationCityCode }}
            {{ freight.destinationDistrictCode ? `/ ${freight.destinationDistrictCode}` : '' }}
          </el-descriptions-item>
          <el-descriptions-item label="起点详细地址">
            {{ freight.originAddress || '无权查看或未填写' }}
          </el-descriptions-item>
          <el-descriptions-item label="终点详细地址" :span="2">
            {{ freight.destinationAddress || '无权查看或未填写' }}
          </el-descriptions-item>
          <el-descriptions-item label="装货联系人">
            {{ freight.loadingContactName || '无权查看或未填写' }}
          </el-descriptions-item>
          <el-descriptions-item label="装货联系电话">
            {{ freight.loadingContactPhone || '无权查看或未填写' }}
          </el-descriptions-item>
          <el-descriptions-item label="卸货联系人">
            {{ freight.unloadingContactName || '无权查看或未填写' }}
          </el-descriptions-item>
          <el-descriptions-item label="卸货联系电话" :span="2">
            {{ freight.unloadingContactPhone || '无权查看或未填写' }}
          </el-descriptions-item>
          <el-descriptions-item label="装货时间">
            {{ labelOf(FreightLoadingTimeTypeLabels, freight.loadingTimeType) }}
            <span v-if="freight.loadingTimeType === FreightLoadingTimeType.SpecifiedRange">
              （{{ formatDateTime(freight.loadingStartAt) }} ~ {{ formatDateTime(freight.loadingEndAt) }}）
            </span>
          </el-descriptions-item>
          <el-descriptions-item label="车辆要求">
            车型：{{ freight.requiredVehicleType ? labelOf(VehicleTypeLabels, freight.requiredVehicleType) : '不限' }}，
            车长：{{ freight.requiredVehicleLength ?? '不限' }} 米，
            载重：{{ freight.requiredLoadWeight ?? '不限' }} 吨
          </el-descriptions-item>
          <el-descriptions-item label="定价">
            {{ labelOf(FreightPricingTypeLabels, freight.pricingType) }}
            （{{ formatMoney(freight.expectedPrice, freight.currencyCode) }}）
          </el-descriptions-item>
          <el-descriptions-item label="货源状态">
            {{ labelOf(FreightStatusLabels, freight.freightStatus) }}
          </el-descriptions-item>
          <el-descriptions-item label="货源版本">V{{ freight.freightVersion }}</el-descriptions-item>
          <el-descriptions-item label="过期时间">{{ formatDateTime(freight.expiresAt) }}</el-descriptions-item>
        </el-descriptions>
      </div>

      <div v-if="isPublisher" class="page-card">
        <el-alert type="info" :closable="false" title="这是您发布的货源，请在「我的货源」中管理。" />
        <div style="margin-top: 12px">
          <el-button type="primary" @click="router.push(`/freights/${freight.id}`)">前往货源管理</el-button>
        </div>
      </div>

      <div v-else class="page-card">
        <h3>提交报价</h3>
        <el-alert
          v-if="qualification && !qualification.isQualified"
          type="warning"
          :closable="false"
          style="margin-bottom: 12px"
          :title="`当前不满足报价资格：${qualification.failedItems.join('、') || '请完善司机档案与证件'}`"
        >
          <template #default>
            <div class="qualification-tip">
              <span v-if="firstFailedCheck?.guidance">{{ firstFailedCheck.guidance }}</span>
              <el-button link type="primary" @click="qualificationDialogVisible = true">
                查看明细与操作指引
              </el-button>
            </div>
          </template>
        </el-alert>
        <el-alert
          v-for="tip in qualification?.expiringCertificates ?? []"
          :key="tip"
          type="info"
          :closable="false"
          style="margin-bottom: 12px"
          :title="tip"
        />

        <el-form label-width="100px" @submit.prevent>
          <el-form-item label="报价车辆" required>
            <el-select v-model="quoteForm.vehicleId" placeholder="选择已通过审核的正常车辆" style="width: 320px">
              <el-option
                v-for="vehicle in availableVehicles"
                :key="vehicle.id"
                :label="`${vehicle.plateNumber}（${labelOf(VehicleTypeLabels, vehicle.vehicleType)}）`"
                :value="vehicle.id"
              />
            </el-select>
            <span v-if="availableVehicles.length === 0" class="form-tip">
              暂无可用车辆，请先在「我的车辆」中新增并提交审核。
            </span>
          </el-form-item>
          <el-form-item label="报价金额" required>
            <el-input-number v-model="quoteForm.quotationAmount" :min="0" :precision="2" :step="10" style="width: 200px" />
            <span class="form-tip">币种：{{ freight.currencyCode }}</span>
          </el-form-item>
          <el-form-item label="报价备注">
            <el-input v-model="quoteForm.quotationRemark" type="textarea" :rows="2" maxlength="500" style="width: 480px" placeholder="选填" />
          </el-form-item>
          <el-form-item>
            <el-button
              type="primary"
              :loading="submittingQuote"
              :disabled="!canSubmitQuote"
              @click="submitQuote"
            >
              提交报价
            </el-button>
          </el-form-item>
        </el-form>
      </div>

      <div class="page-card">
        <h3>我的报价</h3>
        <el-table v-loading="loadingQuotations" :data="myQuotations" border>
          <el-table-column prop="quotationNo" label="报价编号" width="160" />
          <el-table-column label="车辆" width="140">
            <template #default="{ row }">{{ row.vehiclePlateNumberSnapshot }}</template>
          </el-table-column>
          <el-table-column label="报价金额" width="130">
            <template #default="{ row }">{{ formatMoney(row.quotationAmount, row.currencyCode) }}</template>
          </el-table-column>
          <el-table-column label="状态" width="120">
            <template #default="{ row }">
              {{ labelOf(QuotationStatusLabels, row.quotationStatus) }}
            </template>
          </el-table-column>
          <el-table-column label="提交时间" width="170">
            <template #default="{ row }">{{ formatDateTime(row.submittedAt) }}</template>
          </el-table-column>
          <el-table-column label="操作" width="120">
            <template #default="{ row }">
              <el-button link type="primary" @click="router.push(`/quotations/${row.id}`)">
                查看详情
              </el-button>
            </template>
          </el-table-column>
        </el-table>
        <div v-if="!loadingQuotations && myQuotations.length === 0" class="empty-tip">
          暂无报价记录
        </div>
      </div>
    </template>

    <div v-else class="page-card empty-tip">货源不存在或不可见。</div>

    <el-dialog v-model="qualificationDialogVisible" title="报价条件明细" width="680px">
      <el-table v-if="failedChecks.length > 0" :data="failedChecks" border size="small">
        <el-table-column prop="name" label="检查项" width="130" />
        <el-table-column label="未满足原因" min-width="180">
          <template #default="{ row }">{{ row.message || '未满足' }}</template>
        </el-table-column>
        <el-table-column label="操作指引" min-width="240">
          <template #default="{ row }">
            <div class="qualification-tip">
              <span>{{ row.guidance || '—' }}</span>
              <el-button v-if="guideRoute(row.code)" link type="primary" @click="goGuide(guideRoute(row.code)!)">
                前往处理
              </el-button>
            </div>
          </template>
        </el-table-column>
      </el-table>
      <div v-else class="empty-tip">暂未获取到资格判定结果，请点击「刷新资格」重试。</div>
      <template #footer>
        <el-button @click="qualificationDialogVisible = false">关闭</el-button>
        <el-button type="primary" :loading="reloadingQualification" @click="reloadQualification">
          刷新资格
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { useAuthStore } from '@/stores/auth'
import {
  getBrowseFreightDetailApi,
  getDriverQualificationApi,
  getQuotationsByFreightApi,
  getVehiclePageApi,
  submitQuotationApi
} from '@/api'
import type {
  DriverQualificationDto,
  FreightDto,
  QuotationDto,
  VehicleDto
} from '@/types/models'
import {
  FreightLoadingTimeType,
  FreightLoadingTimeTypeLabels,
  FreightPricingTypeLabels,
  FreightStatus,
  FreightStatusLabels,
  QuantityUnitOptions,
  QuotationStatusLabels,
  VehicleAuditStatus,
  VehicleStatus,
  VehicleTypeLabels,
  VolumeUnitOptions,
  WeightUnitOptions,
  labelOf
} from '@/types/enums'
import { formatDateTime, formatMoney } from '@/utils/format'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

const freightId = computed(() => Number(route.params.freightId))
const loading = ref(true)
const freight = ref<FreightDto | null>(null)
const qualification = ref<DriverQualificationDto | null>(null)
const vehicles = ref<VehicleDto[]>([])
const myQuotations = ref<QuotationDto[]>([])
const loadingQuotations = ref(false)
const submittingQuote = ref(false)
const qualificationDialogVisible = ref(false)
const reloadingQualification = ref(false)

const quoteForm = reactive({
  vehicleId: null as number | null,
  quotationAmount: null as number | null,
  quotationRemark: ''
})

const isPublisher = computed(
  () => !!freight.value && !!auth.user && freight.value.publisherUserId === auth.user.userId
)

const availableVehicles = computed(() =>
  vehicles.value.filter(
    (v) => v.vehicleStatus === VehicleStatus.Normal && v.auditStatus === VehicleAuditStatus.Approved
  )
)

const failedChecks = computed(
  () => qualification.value?.checks.filter((c) => !c.passed) ?? []
)

const firstFailedCheck = computed(() => failedChecks.value[0] ?? null)

function guideRoute(code: string): string | null {
  switch (code) {
    case 'DriverProfile':
    case 'DriverStatus':
    case 'DriverAuditStatus':
      return '/driver'
    case 'Certificates':
      return '/driver/certificates'
    default:
      return null
  }
}

function goGuide(path: string): void {
  qualificationDialogVisible.value = false
  router.push(path)
}

async function reloadQualification(): Promise<void> {
  reloadingQualification.value = true
  try {
    await loadQualification()
  } finally {
    reloadingQualification.value = false
  }
}

const canSubmitQuote = computed(() => {
  const current = freight.value
  if (!current) return false
  if (current.freightStatus !== FreightStatus.Recruiting) return false
  if (qualification.value && !qualification.value.isQualified) return false
  return (
    quoteForm.vehicleId !== null &&
    quoteForm.quotationAmount !== null &&
    quoteForm.quotationAmount > 0
  )
})

function unitLabel(options: Array<{ value: number; label: string }>, value: number | null): string {
  if (value === null) return ''
  return options.find((x) => x.value === value)?.label ?? String(value)
}

onMounted(async () => {
  await loadFreight()
  if (!freight.value) {
    return
  }
  await Promise.all([loadQualification(), loadVehicles(), loadMyQuotations()])
})

async function loadFreight(): Promise<void> {
  loading.value = true
  try {
    freight.value = await getBrowseFreightDetailApi(freightId.value)
  } catch {
    freight.value = null
  } finally {
    loading.value = false
  }
}

async function loadQualification(): Promise<void> {
  try {
    qualification.value = await getDriverQualificationApi()
  } catch {
    qualification.value = null
  }
}

async function loadVehicles(): Promise<void> {
  try {
    const result = await getVehiclePageApi(1, 100)
    vehicles.value = result.items
  } catch {
    vehicles.value = []
  }
}

async function loadMyQuotations(): Promise<void> {
  loadingQuotations.value = true
  try {
    myQuotations.value = await getQuotationsByFreightApi(freightId.value)
  } catch {
    myQuotations.value = []
  } finally {
    loadingQuotations.value = false
  }
}

async function submitQuote(): Promise<void> {
  if (!canSubmitQuote.value) {
    // 资格不满足时以明细对话框阻断提交，明确逐项原因与操作指引。
    if (qualification.value && !qualification.value.isQualified) {
      qualificationDialogVisible.value = true
      return
    }
    ElMessage.warning('请完善报价信息')
    return
  }
  submittingQuote.value = true
  try {
    const result = await submitQuotationApi({
      freightId: freightId.value,
      vehicleId: quoteForm.vehicleId as number,
      quotationAmount: quoteForm.quotationAmount as number,
      quotationRemark: quoteForm.quotationRemark.trim() || null
    })
    ElMessage.success('报价已提交')
    await router.push(`/quotations/${result.id}`)
  } catch {
    // 已统一提示。
  } finally {
    submittingQuote.value = false
  }
}
</script>

<style scoped>
.qualification-tip {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
</style>
